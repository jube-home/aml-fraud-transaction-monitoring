/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Parser;
using Jube.Parser.Compiler;
using Jube.Parser.Models;
using Svirfd;
using Jube.Test.Infrastructure;
using log4net;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class RuleSandboxEdgeTests
    {
        private static RuleParseResult Parse(string text)
        {
            var result = RuleParse.Execute(text, RuleParse.GatewayRule, RuleLanguageEnvironment.Create(),
                TestLog.NoOp, RuleParse.DefaultReferences());

            result.Compiled.Should().BeTrue(result.Message);

            return result;
        }

        private static bool Invoke(EntityModelGatewayRule.Match match, string country)
        {
            var data = new DictionaryNoBoxing<string>();
            data.TryAdd("Country", country);
            data.TryAdd("Count", 4);

            return match(data, new Dictionary<string, List<string>>(), new PooledDictionary<string, double>(),
                null, TestLog.NoOp);
        }

        [Fact]
        public async Task APipelineOverUnparseableTextFailsClosedWithoutThrowingAsync()
        {
            var run = await RuleLanguageRunner.RunAsync(
                "Return Payload.Country.ParseDouble().MatchGreater(1).ToBoolean()",
                RuleParse.ActivationRule, new Dictionary<string, string> { ["Payload.Country"] = "abc" });

            run.Error.Should().BeNull("H-57");
            run.Value.Should().Be(false);
        }

        [Fact]
        public async Task IntegerDivisionByZeroIsADoubleDivisionAndDoesNotThrowAsync()
        {
            var run = await RuleLanguageRunner.RunAsync("Return Payload.Count / 0 > 1", RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload.Count"] = "4" });

            run.Error.Should().BeNull("H-58");
            run.Value.Should().Be(true);
        }

        [Fact]
        public void TheAbstractionWrapperRunsTheBodyInASinglePass()
        {
            var wrapped = EngineRuleWrapper.AbstractionRule("Matched = True", false).Text;

            wrapped.Should().Contain("To 0", "H-59");
        }

        [Theory]
        [InlineData("5", true)]
        [InlineData("0", false)]
        public async Task ATrailingLineContinuationCannotJoinTheWrapperAsync(string amount, bool expected)
        {
            var run = await RuleLanguageRunner.RunAsync("Return Payload.Amount > 1 _", RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload.Amount"] = amount });

            run.Error.Should().BeNull("I-32");
            run.Value.Should().Be(expected, "I-32");
        }

        [Fact]
        public async Task AStringBuiltAHundredTimesRunsAsync()
        {
            var text = "Return (" + string.Join(" & ", Enumerable.Repeat("Payload.Country", 100)) + ") = \"" +
                       string.Concat(Enumerable.Repeat("GB", 100)) + "\"";

            var run = await RuleLanguageRunner.RunAsync(text, RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload.Country"] = "GB" });

            run.Error.Should().BeNull("H-60");
            run.Value.Should().Be(true);
        }

        [Fact]
        public async Task SixtyFourRulesThroughACapacityOfEightEvictFiftySixAndAnswerRightAsync()
        {
            using var sandbox = new RuleSandbox(8);

            for (var i = 0; i < 64; i++)
            {
                var match = await sandbox.GetDelegateAsync<EntityModelGatewayRule.Match>(
                    Parse($"Return Payload.Country = \"C{i}\""));

                (await sandbox.RunAsync(() => Invoke(match, $"C{i}"))).Should().BeTrue("H-61");
                (await sandbox.RunAsync(() => Invoke(match, "other"))).Should().BeFalse("H-61");
            }

            sandbox.Count.Should().Be(8);
            sandbox.Evictions.Should().Be(56);
            sandbox.Loads.Should().Be(64);
        }

        [Fact]
        public async Task TheSameRuleThroughTwoDelegateTypesIsTwoEntriesAsync()
        {
            using var sandbox = new RuleSandbox();
            var parsed = Parse("Return Payload.Country = \"GB\"");

            var first = await sandbox.GetDelegateAsync<EntityModelGatewayRule.Match>(parsed);
            var second = await sandbox
                .GetDelegateAsync<Func<DictionaryNoBoxing<string>, Dictionary<string, List<string>>,
                    PooledDictionary<string, double>, PooledDictionary<string, IpResponse>, ILog, bool>>(parsed);

            sandbox.Count.Should().Be(2, "H-62");
            Invoke(first, "GB").Should().BeTrue();
            second(new DictionaryNoBoxing<string>(), new Dictionary<string, List<string>>(),
                new PooledDictionary<string, double>(), null!, TestLog.NoOp).Should().BeFalse();
        }

        [Fact]
        public Task ADisposedSandboxRefusesToLoadAsync()
        {
            var sandbox = new RuleSandbox();
            sandbox.Dispose();

            return sandbox.Awaiting(s => s.GetDelegateAsync<EntityModelGatewayRule.Match>(Parse("Return True")))
                .Should().ThrowAsync<ObjectDisposedException>("H-63");
        }

        [Fact]
        public async Task ACancelledTokenStopsTheRunAsync()
        {
            using var sandbox = new RuleSandbox();
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            await sandbox.Awaiting(s => s.RunAsync(() => true, cancellation.Token))
                .Should().ThrowAsync<OperationCanceledException>("H-64");
        }
    }
}