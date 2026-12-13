/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.
 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Delegation;
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Settings;
using Xunit;

namespace Jube.Test.AskJooby.Delegation
{
    [Trait("Category", "Unit")]
    public sealed class DelegationPolicyTests
    {
        private const string Stable = "assistant-admin";
        private const string Task = "Find the names of the TTL counters on the tenant alpha";

        private static PlanSnapshot Plan(params (PlanStepStatus Status, string? Specialist, string? Stable)[] steps)
        {
            return new PlanSnapshot(1, [
                .. steps.Select((s, i) =>
                    new PlanStepState(i + 1, $"Step {i + 1}", s.Specialist, s.Stable, "seen", s.Status))
            ], null);
        }

        private static DelegationPolicy Policy(double overlap = 0.8, int cap = 6)
        {
            return new DelegationPolicy(new DelegationOptions(overlap, cap));
        }

        [Theory]
        [InlineData("Find the TTL counters", "find the ttl counters", 1.0)]
        [InlineData("Find the TTL counters!", "FIND, the TTL; counters.", 1.0)]
        [InlineData("alpha beta gamma delta", "alpha beta gamma epsilon", 0.6)]
        [InlineData("alpha beta", "gamma delta", 0.0)]
        [InlineData("", "alpha", 0.0)]
        public void TaskTokenOverlapIsTheShareOfWordsTheTwoTasksHaveInCommon(string left, string right,
            double expected)
        {
            TaskTokens.Overlap(TaskTokens.Of(left), TaskTokens.Of(right)).Should().BeApproximately(expected, 0.001);
        }

        [Fact]
        public void ASecondSpawnOfTheSameSpecialistOnANearIdenticalTaskIsADuplicateThatShowsTheEarlierReport()
        {
            var policy = Policy();

            var first = policy.Admit("1", 0, Stable, Task, null);

            first.Admitted.Should().BeTrue();

            policy.RecordReport(first.Ticket,
                "Two counters found.\nTTL-A and TTL-B.\n\n[Turn so far: 1 Joobrik(s) sent out]");

            var second = policy.Admit("1", 0, Stable, Task + " now", null);

            second.Verdict.Should().Be(SpawnVerdict.Duplicate);
            second.Alignment.Should().Be(SpawnAlignment.Repeat);
            second.Message.Should().Contain("already reported this turn").And.Contain("Two counters found.")
                .And.Contain("TTL-A and TTL-B.").And.NotContain("Turn so far");
            policy.Repeats.Should().Be(1);
        }

        [Fact]
        public void ADifferentSpecialistOrADifferentTaskIsNotADuplicate()
        {
            var policy = Policy();

            policy.Admit("1", 0, Stable, Task, null).Admitted.Should().BeTrue();
            policy.Admit("1", 0, "model-risk", Task, null).Admitted.Should().BeTrue();
            policy.Admit("1", 0, Stable, "List every rule owned by the finance team", null).Admitted.Should().BeTrue();
        }

        [Fact]
        public void TheOverlapThresholdIsTheSettingAndAnOverlapJustBelowItIsAllowed()
        {
            var strict = Policy(1.0);

            strict.Admit("1", 0, Stable, "alpha beta gamma", null);
            strict.Admit("1", 0, Stable, "alpha beta gamma delta", null).Admitted.Should().BeTrue();

            var loose = Policy(0.7);

            loose.Admit("1", 0, Stable, "alpha beta gamma", null);
            loose.Admit("1", 0, Stable, "alpha beta gamma delta", null).Verdict.Should().Be(SpawnVerdict.Duplicate);
        }

        [Fact]
        public void ADuplicateStillReportsWhenTheEarlierReportIsNotBackYet()
        {
            var policy = Policy();

            policy.Admit("1", 0, Stable, Task, null);

            policy.Admit("1", 0, Stable, Task, null).Message.Should().Contain("still on the way");
        }

        [Fact]
        public void TheSeventhSpawnFromOneAgentIsRefusedWhileAnotherAgentStillHasItsOwnAllowance()
        {
            var policy = Policy(cap: 6);

            for (var i = 0; i < 6; i++)
            {
                policy.Admit("1", 0, Stable, $"unique{i} task{i} words{i}", null).Admitted.Should().BeTrue();
            }

            var seventh = policy.Admit("1", 0, Stable, "seventh entirely other work", null);

            seventh.Verdict.Should().Be(SpawnVerdict.CapReached);
            seventh.Message.Should().Contain("as many as one agent may send").And.Contain("(6)");

            policy.Admit("2", 1, Stable, "seventh entirely other work", null).Admitted.Should().BeTrue();
        }

        [Fact]
        public void ARefusedSpawnDoesNotUseUpTheAllowance()
        {
            var policy = Policy(cap: 2);

            policy.Admit("1", 0, Stable, Task, null).Admitted.Should().BeTrue();
            policy.Admit("1", 0, Stable, Task, null).Admitted.Should().BeFalse();
            policy.Admit("1", 0, Stable, "something quite different to do", null).Admitted.Should().BeTrue();
            policy.Admit("1", 0, Stable, "a third distinct piece of work", null).Verdict.Should()
                .Be(SpawnVerdict.CapReached);
        }

        [Fact]
        public void ARootSpawnThatMatchesAnOpenStepByStableIsOnPlanAndCarriesTheStepNumber()
        {
            var plan = Plan((PlanStepStatus.Done, null, Stable), (PlanStepStatus.Pending, null, "model-risk"));

            var decision = Policy().Admit("1", 0, "model-risk", Task, plan);

            decision.Admitted.Should().BeTrue();
            decision.Alignment.Should().Be(SpawnAlignment.OnPlan);
            decision.PlanStepNumber.Should().Be(2);
        }

        [Fact]
        public void AnExactSpecialistMatchBeatsAStableMatchAndAnInProgressStepBeatsAPendingOne()
        {
            var plan = Plan((PlanStepStatus.Pending, null, Stable),
                (PlanStepStatus.Pending, "assistant-admin-rules", Stable),
                (PlanStepStatus.InProgress, null, Stable));

            Policy().Admit("1", 0, "assistant-admin-rules", Task, plan).PlanStepNumber.Should().Be(2);
            Policy().Admit("1", 0, Stable, Task, plan).PlanStepNumber.Should().Be(3);
        }

        [Fact]
        public void ASpawnWithNoOpenMatchingStepIsRefusedOnceThenAllowedAndMarkedOffPlan()
        {
            var plan = Plan((PlanStepStatus.Done, null, Stable), (PlanStepStatus.Pending, null, null));
            var policy = Policy();

            var first = policy.Admit("1", 0, Stable, Task, plan);

            first.Verdict.Should().Be(SpawnVerdict.OffPlanRefused);
            first.Message.Should().Contain("Add a step").And.Contain("answer that part directly");

            var second = policy.Admit("1", 0, Stable, Task, plan);

            second.Admitted.Should().BeTrue();
            second.Alignment.Should().Be(SpawnAlignment.OffPlan);
            second.PlanStepNumber.Should().BeNull();
            policy.OffPlanSpawns.Should().Be(1);

            policy.Admit("1", 0, "model-risk", "other work for another one", plan).Verdict.Should()
                .Be(SpawnVerdict.OffPlanRefused, "each specialist is held back once on its own");
        }

        [Fact]
        public void ARepeatOfAnOffPlanSpawnIsStillCaughtAsADuplicate()
        {
            var plan = Plan((PlanStepStatus.Done, null, Stable));
            var policy = Policy();

            policy.Admit("1", 0, Stable, Task, plan);
            policy.Admit("1", 0, Stable, Task, plan).Alignment.Should().Be(SpawnAlignment.OffPlan);
            policy.Admit("1", 0, Stable, Task, plan).Verdict.Should().Be(SpawnVerdict.Duplicate);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WithNoPlanOrBelowTheRootNothingIsRefusedForBeingOffPlan(bool belowRoot)
        {
            var plan = belowRoot ? Plan((PlanStepStatus.Done, null, Stable)) : null;

            var decision = Policy().Admit("1", belowRoot ? 1 : 0, Stable, Task, plan);

            decision.Admitted.Should().BeTrue();
            decision.Alignment.Should().Be(SpawnAlignment.None);
            decision.PlanStepNumber.Should().BeNull();
        }

        [Fact]
        public void TheReportExcerptKeepsThreeLinesAndDropsTheTurnTally()
        {
            DelegationPolicy.Excerpt("one\n\ntwo\nthree\nfour\n\n[Turn so far: 2 Joobrik(s)]").Should()
                .Be("one\ntwo\nthree");

            DelegationPolicy.Excerpt(new string('x', 900)).Should().HaveLength(503).And.EndWith("...");
        }

        [Fact]
        public void TheOptionsComeFromTheSettingsSnapshotWithTheDocumentedDefaults()
        {
            var options = DelegationOptionsFactory.From(AskJoobySettingsSnapshot.FromEnvironment(null));

            options.Should().Be(DelegationOptions.Default);
            options.DuplicateOverlap.Should().Be(0.8);
            options.MaxSpawnsPerAgent.Should().Be(6);
        }

        [Fact]
        public void TheGeneralPromptIsSplitIntoLabelledParagraphsInAFixedOrder()
        {
            var labels = GeneralPromptLabels();

            labels.Should().Equal("Delegation", "Workflows", "Validation", "Retrieval and grounding", "SQL and R",
                "Memory", "Stopping", "Answering");
        }

        [Fact]
        public void TheGeneralPromptSaysToDelegateForLiveDataOrChangeAndNoLongerHandsOverBeforeAnySearching()
        {
            var text = Jube.AskJooby.Agents.Basic.GeneralPrompt.Text;

            text.Should().Contain(
                "Delegate when the request needs live data or a change; answer directly when retrieved or already-held knowledge covers it.");

            text.Should().NotContain("before any searching");
            text.Should().NotContain("never a reason to research first");
            text.Should().Contain("Never report work as finished on the strength of a save.");

            Jube.AskJooby.Agents.Basic.AgentDefinitions.All["general"].Instructions.Should().StartWith(text);
        }

        private static List<string> GeneralPromptLabels()
        {
            return
            [
                .. Jube.AskJooby.Agents.Basic.GeneralPrompt.Text.Split("\n\n")
                    .Select(p => p[1..p.IndexOf(']')])
            ];
        }
    }
}