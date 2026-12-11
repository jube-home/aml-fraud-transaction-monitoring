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
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Pipeline.Support;
using Xunit;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class GatewayReplayAuditTests
    {
        private static EntityModelGatewayRule Rule()
        {
            return new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "Gateway",
                GatewaySample = 0,
                MaxResponseElevation = 6,
                GatewayRuleCompileDelegate = (_, _, _, _, _) => true
            };
        }

        [Fact]
        public async Task AReplayEvaluatesAndMatchesTheGatewayRuleWhateverTheDrawAndLeavesEveryCounterUntouchedAsync()
        {
            var context = AuditContextBuilder.Create(0.99, 7);
            var rule = Rule();
            context.Snapshot.ModelGatewayRules.Add(rule);

            await context.ExecuteGatewayRulesAsync();

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit.Should().Be(6);
            rule.EvaluationCounter.Should().Be(0);
            rule.ActivationCounter.Should().Be(0);
            context.EntityAnalysisModel.Counters.ModelInvokeGatewayCounter.Should().Be(0);
        }

        [Fact]
        public async Task ALiveTransactionWithTheSameDrawAboveTheSampleMatchesNothingAndAMatchCountsItselfAsync()
        {
            var live = AuditContextBuilder.Create(0.99);
            var liveRule = Rule();
            live.Snapshot.ModelGatewayRules.Add(liveRule);

            await live.ExecuteGatewayRulesAsync();

            var sampled = AuditContextBuilder.Create();
            var sampledRule = Rule();
            sampledRule.GatewaySample = 0.5;
            sampled.Snapshot.ModelGatewayRules.Add(sampledRule);

            await sampled.ExecuteGatewayRulesAsync();

            using var scope = new AssertionScope();
            live.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
            liveRule.EvaluationCounter.Should().Be(0);
            sampled.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            sampledRule.EvaluationCounter.Should().Be(1);
            sampledRule.ActivationCounter.Should().Be(1);
            sampled.EntityAnalysisModel.Counters.ModelInvokeGatewayCounter.Should().Be(1);
            sampledRule.ActivationCounterDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }
    }
}
