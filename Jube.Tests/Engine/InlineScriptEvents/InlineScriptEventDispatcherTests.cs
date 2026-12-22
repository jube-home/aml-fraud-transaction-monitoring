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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.InlineScriptEvents;
using Xunit;

namespace Jube.Test.Engine.InlineScriptEvents
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptEventDispatcherTests
    {
        [Fact]
        public async Task WithNoEventMethodsTheValueIsReturnedUnchangedAsync()
        {
            var context = InlineScriptEventTestHost.NewContext();

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            outcome.Should().Be(new InlineScriptEventOutcome<double>(false, 75d));
            context.HasEvent(InlineScriptEventKind.AbstractionRule, EventPhase.After).Should().BeFalse();
        }

        [Fact]
        public async Task AMethodReturningTrueAppliesItsValueAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Cap", """
                    [AbstractionRuleEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = Math.Min(e.Value, 50); return Task.FromResult(true); }
                """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            outcome.Value.Should().Be(50);
            outcome.Cancel.Should().BeFalse();
        }

        [Fact]
        public async Task AMethodReturningFalseLeavesTheValueAndCancelAsTheyWereAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Undecided", """
                    [AbstractionRuleEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 1; e.Cancel = true; return Task.FromResult(false); }
                """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            outcome.Should().Be(new InlineScriptEventOutcome<double>(false, 75d));
        }

        [Fact]
        public async Task AMethodThatThrowsLeavesTheValueAndTheNextMethodStillRunsAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null,
                InlineScriptEventTestHost.Script("Faulty", """
                                                               [AbstractionRuleEvent]
                                                               public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 1; throw new InvalidOperationException("broken"); }
                                                           """),
                InlineScriptEventTestHost.Script("Healthy", """
                                                                [AbstractionRuleEvent]
                                                                public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value += 5; return Task.FromResult(true); }
                                                            """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            outcome.Value.Should().Be(80);
        }

        [Fact]
        public async Task MethodsRunInPriorityOrderThenInTheOrderOfRegistrationAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null,
                InlineScriptEventTestHost.Script("Last", """
                                                             [AbstractionRuleEvent(Priority = 5)]
                                                             public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = e.Value * 10 + 3; return Task.FromResult(true); }
                                                         """),
                InlineScriptEventTestHost.Script("First", """
                                                              [AbstractionRuleEvent]
                                                              public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = e.Value * 10 + 1; return Task.FromResult(true); }
                                                          """),
                InlineScriptEventTestHost.Script("Second", """
                                                               [AbstractionRuleEvent]
                                                               public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = e.Value * 10 + 2; return Task.FromResult(true); }
                                                           """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 0d);

            outcome.Value.Should().Be(123);
        }

        [Fact]
        public async Task AMethodNamedForAnotherItemIsNotRunAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Named", """
                    [AbstractionRuleEvent(Name = "Volume")]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 1; return Task.FromResult(true); }
                """));

            var other = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Count", 75d);
            var named = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            other.Value.Should().Be(75);
            named.Value.Should().Be(1);
        }

        [Fact]
        public async Task AMethodWithAGuidOnlyRunsForThatGuidAsync()
        {
            var guid = Guid.Parse("bc81ff60-3254-4f1a-9003-ecae5e114142");

            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("ByGuid", """
                    [ActivationRuleEvent(Guid = "bc81ff60-3254-4f1a-9003-ecae5e114142")]
                    public Task<bool> Run(Context context, InlineScriptEvent<bool> e) { e.Value = false; return Task.FromResult(true); }
                """));

            var other = await context.RaiseAfterAsync(InlineScriptEventKind.ActivationRule, 1, Guid.NewGuid(), "A",
                true);
            var matched = await context.RaiseAfterAsync(InlineScriptEventKind.ActivationRule, 1, guid, "A", true);

            other.Value.Should().BeTrue();
            matched.Value.Should().BeFalse();
        }

        [Fact]
        public async Task TheMethodIsToldWhichItemItRunsForAsync()
        {
            var guid = Guid.NewGuid();

            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Identity", """
                    [TtlCounterEvent(Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e)
                    {
                        context.Bag["Seen"] = $"{e.Kind}|{e.Phase}|{e.Id}|{e.Guid}|{e.Name}|{e.Reprocessing}";
                        return Task.FromResult(true);
                    }
                """));

            await context.RaiseBeforeAsync<double>(InlineScriptEventKind.TtlCounter, 42, guid, "Declines");

            context.Bag["Seen"].Should().Be($"TtlCounter|Before|42|{guid}|Declines|False");
        }

        [Fact]
        public async Task CancelIsCarriedToTheOutcomeAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Supply", """
                    [TtlCounterEvent(Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 9; e.Cancel = true; return Task.FromResult(true); }
                """));

            var outcome = await context.RaiseBeforeAsync<double>(InlineScriptEventKind.TtlCounter, 1, null, "Declines");

            outcome.Should().Be(new InlineScriptEventOutcome<double>(true, 9d));
        }

        [Fact]
        public async Task PropertiesAreAddedToThePayloadOnTheRequestThreadAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Stamp", """
                    [ReportTable]
                    public string Version { get; set; }

                    [AbstractionCalculationEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { Version = "2026.11"; return Task.FromResult(true); }
                """));

            await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionCalculation, 1, null, "Ratio", 1d);

            context.EntityAnalysisModelInstanceEntryPayload.Payload["Version"].AsString().Should().Be("2026.11");

            context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Should().ContainSingle()
                .Which.KeyValueString.Should().Be("2026.11");
        }

        [Fact]
        public async Task PropertiesAreNotAddedToThePayloadWhenTheMethodReturnsFalseAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Stamp", """
                    public string Version { get; set; }

                    [AbstractionCalculationEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { Version = "2026.11"; return Task.FromResult(false); }
                """));

            await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionCalculation, 1, null, "Ratio", 1d);

            context.EntityAnalysisModelInstanceEntryPayload.Payload.ContainsKey("Version").Should().BeFalse();
        }

        [Theory]
        [InlineData(InlineScriptEventKind.Sanction)]
        [InlineData(InlineScriptEventKind.TtlCounter)]
        [InlineData(InlineScriptEventKind.AbstractionRule)]
        public void EventsRaisedInsideTheParallelReadStagesDoNotExtractProperties(InlineScriptEventKind kind)
        {
            InlineScriptEventCatalogue.Of(kind).ExtractsProperties.Should().BeFalse();
        }

        [Fact]
        public async Task PropertiesAreNotAddedToThePayloadInsideAParallelReadStageAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Stamp", """
                    public string Version { get; set; }

                    [TtlCounterEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { Version = "2026.11"; e.Value = 2; return Task.FromResult(true); }
                """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.TtlCounter, 1, null, "Declines", 1d);

            outcome.Value.Should().Be(2);
            context.EntityAnalysisModelInstanceEntryPayload.Payload.ContainsKey("Version").Should().BeFalse();
        }

        [Fact]
        public async Task TheSwitchInTheEnvironmentStopsEveryMethodAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(
                new Dictionary<string, string> { ["EnableInlineScriptEvents"] = "False" },
                InlineScriptEventTestHost.Script("Cap", """
                                                            [AbstractionRuleEvent]
                                                            public Task<bool> Run(Context context, InlineScriptEvent<double> e) { e.Value = 1; return Task.FromResult(true); }
                                                        """));

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            outcome.Value.Should().Be(75);
            context.HasEvent(InlineScriptEventKind.AbstractionRule, EventPhase.After).Should().BeFalse();
        }

        [Fact]
        public async Task EachMethodIsTimedOnASampledInvocationAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Cap", """
                    [AbstractionRuleEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { return Task.FromResult(true); }
                """));

            await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);
            await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 2, null, "Count", 75d);

            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.InlineScriptEvents
                .Should().ContainSingle().Which.Key.Should().Be("AbstractionRule.After:Cap.Run");
        }

        [Fact]
        public async Task NoTimingIsKeptOnAnInvocationThatIsNotSampledAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Cap", """
                    [AbstractionRuleEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<double> e) { return Task.FromResult(true); }
                """));

            context.LogSampled = false;

            await context.RaiseAfterAsync(InlineScriptEventKind.AbstractionRule, 1, null, "Volume", 75d);

            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Should().BeNull();
        }

        [Fact]
        public async Task AStageMethodCanSkipAStageThatMayBeSkippedAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Skip", """
                    [StageEvent(Stage = InvokeStage.Sanctions, Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            (await context.StageBeforeAsync(InvokeStage.Sanctions)).Should().BeTrue();
            (await context.StageBeforeAsync(InvokeStage.TtlCounters)).Should().BeFalse();
        }

        [Fact]
        public async Task ARequestToSkipAStageThatCannotBeSkippedIsIgnoredAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Skip", """
                    [StageEvent(Stage = InvokeStage.WriteResponse, Phase = EventPhase.Before)]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            (await context.StageBeforeAsync(InvokeStage.WriteResponse, false)).Should().BeFalse();
        }

        [Fact]
        public async Task TheBagCarriesStateFromOneMethodToAnotherAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Pair", """
                    [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
                    public Task<bool> Start(Context context, InlineScriptEvent e) { context.Bag["Mark"] = 7; return Task.FromResult(true); }

                    public int? Mark { get; set; }

                    [StageEvent(Stage = InvokeStage.Gateway)]
                    public Task<bool> Stop(Context context, InlineScriptEvent e) { Mark = (int)context.Bag["Mark"] + 1; return Task.FromResult(true); }
                """));

            await context.StageBeforeAsync(InvokeStage.Gateway);
            await context.StageAfterAsync(InvokeStage.Gateway);

            context.EntityAnalysisModelInstanceEntryPayload.Payload["Mark"].AsInt().Should().Be(8);
        }

        [Fact]
        public async Task AMutationOfAReferenceValueIsTheScriptsToUndoAsync()
        {
            var context = InlineScriptEventTestHost.NewContext(null, InlineScriptEventTestHost.Script("Rekey", """
                    [CreateCaseEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<CreateCase> e) { e.Value.CaseKey = "Changed"; return Task.FromResult(false); }
                """));

            var createCase = new Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement.CreateCase
            {
                CaseKey = "AccountId"
            };

            var outcome = await context.RaiseAfterAsync(InlineScriptEventKind.CreateCase, 1, null, "Rule", createCase);

            outcome.Value.Should().BeSameAs(createCase);
            createCase.CaseKey.Should().Be("Changed");
        }
    }
}