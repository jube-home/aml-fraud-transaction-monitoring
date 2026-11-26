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
using Jube.Test.Infrastructure;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using EntityAnalysisModelAbstractionRule =
    Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelAbstractionRule;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ExecuteAbstractionRulesWithoutSearchKeysExtensionsTests
    {
        private static EntityAnalysisModelAbstractionRule NewRule(string name,
            EntityAnalysisModelAbstractionRule.Match match,
            bool search = false, bool reportTable = false)
        {
            return new EntityAnalysisModelAbstractionRule
            {
                Id = 1,
                Name = name,
                Search = search,
                ReportTable = reportTable,
                AbstractionRuleCompileDelegate = match
            };
        }

        private static Context NewContext(params EntityAnalysisModelAbstractionRule[] rules)
        {
            var entityAnalysisModel = new EntityAnalysisModel();
            entityAnalysisModel.Snapshot.ModelAbstractionRules.AddRange(rules);

            var payload = new DictionaryNoBoxing<string>();
            payload.Add("Currency", "AED");
            payload.Add("CurrencyAmount", 123.45);

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = payload,
                    Dictionary = new PooledDictionary<string, double>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid()
                },
                Random = new Random(),
                Log = TestLog.NoOp,
                Stopwatch = Stopwatch.StartNew(),
                LogSampled = true
            };
        }

        [Fact]
        public async Task ARuleThatMatchesAddsOneToTheAbstractionDictionaryAsync()
        {
            var rule = NewRule("HighAmount", (data, _, _, _, _, _) => (string)data["Currency"] == "AED");
            var context = NewContext(rule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["HighAmount"].Should().Be(1);
        }

        [Fact]
        public async Task ARuleThatDoesNotMatchAddsZeroToTheAbstractionDictionaryAsync()
        {
            var rule = NewRule("NeverMatches", (_, _, _, _, _, _) => false);
            var context = NewContext(rule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["NeverMatches"].Should().Be(0);
        }

        [Fact]
        public async Task ARuleFlaggedAsSearchIsSkippedEntirelyByThisExtensionAsync()
        {
            var wasEvaluated = false;

            var searchRule = NewRule("SearchRule", (_, _, _, _, _, _) =>
            {
                wasEvaluated = true;

                return true;
            }, true);

            var context = NewContext(searchRule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            wasEvaluated.Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction.ContainsKey("SearchRule").Should().BeFalse();
        }

        [Fact]
        public async Task MultipleNonSearchRulesAllRunIndependentlyAsync()
        {
            var first = NewRule("First", (_, _, _, _, _, _) => true);
            var second = NewRule("Second", (_, _, _, _, _, _) => false);
            var context = NewContext(first, second);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["First"].Should().Be(1);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Second"].Should().Be(0);
        }

        [Fact]
        public async Task AnExceptionThrownByARuleIsCaughtAndSubsequentRulesStillRunAsync()
        {
            var secondEvaluated = false;
            var throwing = NewRule("Throws", (_, _, _, _, _, _) => throw new InvalidOperationException("boom"));

            var second = NewRule("Second", (_, _, _, _, _, _) =>
            {
                secondEvaluated = true;

                return true;
            });

            var context = NewContext(throwing, second);

            var act = async () => await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            await act.Should().NotThrowAsync();
            secondEvaluated.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction.ContainsKey("Throws").Should().BeFalse();
        }

        [Fact]
        public async Task AReportTableRuleAddsAnArchiveKeyWithTheAbstractionValueAsync()
        {
            var rule = NewRule("Reported", (_, _, _, _, _, _) => true, reportTable: true);
            var context = NewContext(rule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Should().ContainSingle();
            var archiveKey = context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys[0];
            archiveKey.Key.Should().Be("Reported");
            archiveKey.KeyValueFloat.Should().Be(1);
            archiveKey.ProcessingTypeId.Should().Be(5);
        }

        [Fact]
        public async Task ARuleWithoutReportTableDoesNotAddAnArchiveKeyAsync()
        {
            var rule = NewRule("NotReported", (_, _, _, _, _, _) => true, reportTable: false);
            var context = NewContext(rule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Should().BeEmpty();
        }

        [Fact]
        public async Task WhenSampledTheStageTimingRecordsOneItemPerNonSearchRuleAsync()
        {
            var rule = NewRule("Rule", (_, _, _, _, _, _) => true);
            var context = NewContext(rule);

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            var stages = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages;
            stages.Should().NotBeNull();
            stages!.AbstractionRulesWithoutSearchKeys.Should().NotBeNull();
            stages.AbstractionRulesWithoutSearchKeys!.Items.Should().ContainKey("Rule");
        }

        [Fact]
        public async Task WhenNotSampledNoStageTimingIsBuiltButBusinessLogicStillRunsAsync()
        {
            var rule = NewRule("Rule", (_, _, _, _, _, _) => true);
            var context = NewContext(rule);
            context.LogSampled = false;

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Rule"].Should().Be(1);
        }

        [Fact]
        public async Task WithNoRulesConfiguredNothingThrowsAndAbstractionStaysEmptyAsync()
        {
            var context = NewContext();

            var act = async () => await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            await act.Should().NotThrowAsync();
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction.Should().BeEmpty();
        }

        [Fact]
        public async Task AnEventMethodCanReplaceTheValueOfAnAbstractionRuleAsync()
        {
            var context = NewContext(NewRule("HighAmount", (_, _, _, _, _, _) => true));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Replace", """
                    [AbstractionRuleEvent(Name = "HighAmount")]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value += 4; return Task.FromResult(true); }
                """));

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["HighAmount"].Should().Be(5);
        }

        [Fact]
        public async Task AnEventMethodCanSupplyTheValueSoThatTheAbstractionRuleIsNotEvaluatedAsync()
        {
            var runs = 0;

            var context = NewContext(NewRule("HighAmount", (_, _, _, _, _, _) =>
            {
                runs++;

                return true;
            }));

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Supply", """
                    [AbstractionRuleEvent(Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 9; e.Cancel = true; return Task.FromResult(true); }
                """));

            await context.ExecuteAbstractionRulesWithoutSearchKeysAsync();

            runs.Should().Be(0);
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["HighAmount"].Should().Be(9);
        }
    }
}
