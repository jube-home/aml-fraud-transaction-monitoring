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

using System.Threading.Tasks;
using System;
using System.Diagnostics;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class GatewayRulesExtensionsTests
    {
        private static EntityModelGatewayRule NewRule(string name, double gatewaySample,
            EntityModelGatewayRule.Match match, double maxResponseElevation = 0)
        {
            return new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = name,
                GatewaySample = gatewaySample,
                GatewayRuleCompileDelegate = match,
                MaxResponseElevation = maxResponseElevation
            };
        }

        private static Context NewContext(double randomDraw = 0.0, params EntityModelGatewayRule[] rules)
        {
            var entityAnalysisModel = new EntityAnalysisModel();
            entityAnalysisModel.Snapshot.ModelGatewayRules.AddRange(rules);

            var payload = new DictionaryNoBoxing<string>();
            payload.Add("Currency", "AED");
            payload.Add("CurrencyAmount", 123.45);
            payload.Add("AccountId", "Test5");

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = payload,
                    Dictionary = new PooledDictionary<string, double>(),
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Random = new FixedRandom(randomDraw),
                Log = TestLog.NoOp,
                Stopwatch = Stopwatch.StartNew(),
                LogSampled = true
            };
        }

        [Fact]
        public async Task ARuleThatMatchesSetsMatchedGatewayRuleAndTheResponseElevationLimitAsync()
        {
            var rule = NewRule("HighAmount", 1.0,
                (data, _, _, _, _) => (string)data["Currency"] == "AED", 42);

            var context = NewContext(0.0, rule);

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit.Should().Be(42);
        }

        [Fact]
        public async Task ARuleThatDoesNotMatchLeavesMatchedGatewayRuleFalseAsync()
        {
            var rule = NewRule("NeverMatches", 1.0, (_, _, _, _, _) => false);
            var context = NewContext(0.0, rule);

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
        }

        [Fact]
        public async Task ARuleIsSkippedEntirelyWhenTheRandomGatewaySampleIsAtOrAboveItsThresholdAsync()
        {
            var wasEvaluated = false;

            var rule = NewRule("LowSample", 0.1, (_, _, _, _, _) =>
            {
                wasEvaluated = true;

                return true;
            });

            var context = NewContext(0.5, rule);

            await context.ExecuteGatewayRulesAsync();

            wasEvaluated.Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
        }

        [Fact]
        public async Task ARuleRunsWhenTheRandomGatewaySampleIsBelowItsThresholdAsync()
        {
            var wasEvaluated = false;

            var rule = NewRule("HighSample", 0.9, (_, _, _, _, _) =>
            {
                wasEvaluated = true;

                return false;
            });

            var context = NewContext(0.5, rule);

            await context.ExecuteGatewayRulesAsync();

            wasEvaluated.Should().BeTrue();
        }

        [Fact]
        public async Task TheFirstMatchingRuleStopsEvaluationOfSubsequentRulesAsync()
        {
            var secondRuleEvaluated = false;
            var first = NewRule("First", 1.0, (_, _, _, _, _) => true, 10);

            var second = NewRule("Second", 1.0, (_, _, _, _, _) =>
            {
                secondRuleEvaluated = true;

                return true;
            }, 99);

            var context = NewContext(0.0, first, second);

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit.Should().Be(10);
            secondRuleEvaluated.Should().BeFalse();
        }

        [Fact]
        public async Task ARuleThatDoesNotMatchAllowsTheNextRuleToStillBeEvaluatedAsync()
        {
            var secondRuleEvaluated = false;
            var first = NewRule("First", 1.0, (_, _, _, _, _) => false);

            var second = NewRule("Second", 1.0, (_, _, _, _, _) =>
            {
                secondRuleEvaluated = true;

                return true;
            }, 5);

            var context = NewContext(0.0, first, second);

            await context.ExecuteGatewayRulesAsync();

            secondRuleEvaluated.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit.Should().Be(5);
        }

        [Fact]
        public async Task AnExceptionThrownByARuleIsCaughtAndSubsequentRulesStillRunAsync()
        {
            var secondRuleEvaluated = false;

            var throwingRule = NewRule("Throws", 1.0,
                (_, _, _, _, _) => throw new InvalidOperationException("boom"));

            var second = NewRule("Second", 1.0, (_, _, _, _, _) =>
            {
                secondRuleEvaluated = true;

                return false;
            });

            var context = NewContext(0.0, throwingRule, second);

            var act = async () => await context.ExecuteGatewayRulesAsync();

            await act.Should().NotThrowAsync();
            secondRuleEvaluated.Should().BeTrue();
        }

        [Fact]
        public async Task EvaluationCounterIncrementsForEveryRuleTestedRegardlessOfMatchAsync()
        {
            var rule = NewRule("Counted", 1.0, (_, _, _, _, _) => false);
            var context = NewContext(0.0, rule);

            await context.ExecuteGatewayRulesAsync();
            await context.ExecuteGatewayRulesAsync();

            rule.EvaluationCounter.Should().Be(2);
        }

        [Fact]
        public async Task ActivationCounterOnlyIncrementsWhenTheRuleActuallyMatchesAsync()
        {
            var matching = NewRule("Matches", 1.0, (_, _, _, _, _) => true);
            var nonMatching = NewRule("DoesNotMatch", 1.0, (_, _, _, _, _) => false);
            var context = NewContext(0.0, matching, nonMatching);

            await context.ExecuteGatewayRulesAsync();

            matching.ActivationCounter.Should().Be(1);
            nonMatching.ActivationCounter.Should().Be(0);
        }

        [Fact]
        public async Task ModelInvokeGatewayCounterIncrementsOnTheModelWhenARuleMatchesAsync()
        {
            var rule = NewRule("Matches", 1.0, (_, _, _, _, _) => true);
            var context = NewContext(0.0, rule);

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModel.Counters.ModelInvokeGatewayCounter.Should().Be(1);
        }

        [Fact]
        public async Task WhenSampledTheGatewayStageTimingIsPopulatedWithOneItemPerRuleTestedAsync()
        {
            var matching = NewRule("Matches", 1.0, (_, _, _, _, _) => true);
            var context = NewContext(0.0, matching);

            await context.ExecuteGatewayRulesAsync();

            var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages;
            stages.Should().NotBeNull();
            stages!.Gateway.Should().NotBeNull();
            stages.Gateway!.Items.Should().ContainKey("Matches");
        }

        [Fact]
        public async Task WhenNotSampledNoStageTimingIsBuiltAtAllAsync()
        {
            var rule = NewRule("Rule", 1.0, (_, _, _, _, _) => true);
            var context = NewContext(0.0, rule);
            context.LogSampled = false;

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
        }

        [Fact]
        public async Task WithNoRulesConfiguredAtAllNothingMatchesAndNoExceptionIsThrownAsync()
        {
            var context = NewContext();

            var act = async () => await context.ExecuteGatewayRulesAsync();

            await act.Should().NotThrowAsync();
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
        }

        [Fact]
        public async Task AnEventMethodCanVetoAGatewayRuleThatMatchedAsync()
        {
            var context = NewContext(0.0, NewRule("HighAmount", 1.0, (_, _, _, _, _) => true, 42));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Veto", """
                    [GatewayRuleEvent(Name = "HighAmount")]
                    public Task<bool> Run(Context context, InlineScriptEvent<bool> e) { e.Value = false; return Task.FromResult(true); }
                """));

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeFalse();
        }

        [Fact]
        public async Task AnEventMethodCanMatchAGatewayRuleThatDidNotAsync()
        {
            var context = NewContext(0.0, NewRule("NeverMatches", 1.0, (_, _, _, _, _) => false, 42));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Force", """
                    [GatewayRuleEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<bool> e) { e.Value = true; return Task.FromResult(true); }
                """));

            await context.ExecuteGatewayRulesAsync();

            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationLimit.Should().Be(42);
        }

        [Fact]
        public async Task AnEventMethodCanSupplyTheOutcomeSoThatTheGatewayRuleIsNotEvaluatedAsync()
        {
            var rule = NewRule("HighAmount", 1.0, (_, _, _, _, _) => false);
            var context = NewContext(0.0, rule);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Supply", """
                    [GatewayRuleEvent(Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent<bool> e) { e.Value = true; e.Cancel = true; return Task.FromResult(true); }
                """));

            await context.ExecuteGatewayRulesAsync();

            rule.Counters.EvaluationCounter.Should().Be(0);
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
        }
    }
}
