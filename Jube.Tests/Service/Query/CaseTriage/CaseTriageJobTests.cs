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
using Jube.Dto.Options;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.CaseTriage;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.CaseNarrative;
using Jube.Test.Service.Repository.CaseNote;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.CaseTriage
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseTriageJobTests(DatabaseFixture fx)
    {
        private const string Reply =
            "{\"outcome\":\"confirmed\",\"reason\":\"Funds moved through three new payees.\",\"evidence\":[\"Three new payees in one day\"]}";

        private CaseTriageJob Job(FakeCaseNarrativeAgent agent, params Guid[] workflows) =>
            JobWith(agent, "25", null, workflows);

        private CaseTriageJob JobWith(FakeCaseNarrativeAgent agent, string maximum, AttemptBackoff? backoff,
            params Guid[] workflows) =>
            new(fx.ConnectionString, TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["CaseTriageUsers"] = fx.Seed.UserWithPermission,
                ["CaseTriageWorkflows"] = string.Join(",", workflows),
                ["CaseTriageMaximumCases"] = maximum
            }), agent, TestLog.NoOp, backoff);

        private async Task CleanAsync(int caseId)
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.CaseAgentRun.Where(w => w.CaseId == caseId).DeleteAsync();
            await dbContext.CaseEvent.Where(w => w.CaseId == caseId && w.CaseEventTypeId == 29).DeleteAsync();
        }

        [Fact]
        public async Task TheCycleIsSteppedOverWhenAskJoobyIsNotAvailableAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Reply = Reply, Available = false };

            var written = await Job(agent, seed.CaseWorkflowGuid).RunAsync();

            written.Should().Be(0);
            agent.Calls.Should().BeEmpty();

            await using var dbContext = fx.GetDbContext();
            (await dbContext.CaseAgentRun.AnyAsync(w => w.CaseId == seed.CaseId)).Should().BeFalse();
        }

        [Fact]
        public async Task AnOpenCaseInAListedWorkflowGetsAPendingRecommendationWithGovernanceEvidenceAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Reply = Reply };

            try
            {
                await Job(agent, seed.CaseWorkflowGuid).RunAsync();

                await using var dbContext = fx.GetDbContext();
                var run = await dbContext.CaseAgentRun.SingleAsync(w => w.CaseId == seed.CaseId);
                run.StateId.Should().Be((short)CaseAgentRunState.Pending);
                run.RecommendedOutcomeId.Should().Be(1);
                run.Rationale.Should().Contain("three new payees");
                run.Evidence.Should().Contain("Three new payees");
                run.AskJoobyConversationId.Should().Be(77);
                run.FactsHash.Should().HaveLength(64);
                run.AgentDefinitionHash.Should()
                    .Be(CaseTriagePrompt.DefinitionHash(CaseTriagePrompt.ForCase(seed.CaseKey, seed.CaseKeyValue,
                        seed.CaseId)));
                // ReSharper disable once AccessToDisposedClosure
                agent.Calls.Should().ContainSingle(c =>
                    // ReSharper disable once AccessToDisposedClosure
                    // ReSharper disable once AccessToDisposedClosure
                    c.Prompt == CaseTriagePrompt.ForCase(seed.CaseKey, seed.CaseKeyValue, seed.CaseId)
                    && c.PageContext.Contains("triage"));

                var recommended = await dbContext.CaseEvent.SingleAsync(w => w.CaseId == seed.CaseId
                                                                             && w.CaseEventTypeId == 29);
                (recommended.After, recommended.CreatedUser).Should().Be(("1", fx.Seed.UserWithPermission));
            }
            finally
            {
                await CleanAsync(seed.CaseId);
            }
        }

        [Fact]
        public async Task AWorkflowThatIsNotListedIsNeverTriagedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Reply = Reply };

            await Job(agent, Guid.NewGuid()).RunAsync();
            await Job(agent).RunAsync();

            // ReSharper disable once AccessToDisposedClosure
            agent.Calls.Should().NotContain(c => c.PageContext.Contains(seed.CaseKeyValue));
            await using var dbContext = fx.GetDbContext();
            (await dbContext.CaseAgentRun.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
        }

        [Fact]
        public async Task ACaseTheJobUserHoldsNoRoleGrantForIsNeverTriagedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);

            await using (var db = fx.GetDbContext())
            {
                // ReSharper disable once AccessToDisposedClosure
                await db.CaseWorkflowStatusRole.Where(w => w.CaseWorkflowStatusGuid == seed.CaseWorkflowStatusGuid)
                    .DeleteAsync();
            }

            var agent = new FakeCaseNarrativeAgent { Reply = Reply };

            var written = await Job(agent, seed.CaseWorkflowGuid).RunAsync();

            written.Should().Be(0);
            // ReSharper disable once AccessToDisposedClosure
            agent.Calls.Should().NotContain(c => c.PageContext.Contains(seed.CaseKeyValue));
            await using var dbContext = fx.GetDbContext();
            (await dbContext.CaseAgentRun.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
        }

        [Fact]
        public async Task ARecommendationIsNotRemadeWhileTheFactsAreUnchangedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Reply = Reply };
            var job = Job(agent, seed.CaseWorkflowGuid);

            try
            {
                await job.RunAsync();
                await job.RunAsync();

                agent.Calls.Count(c => c.PageContext.Contains(seed.CaseKeyValue)).Should().Be(1);
            }
            finally
            {
                await CleanAsync(seed.CaseId);
            }
        }

        [Fact]
        public async Task ANewNoteChangesTheFactsAndSupersedesThePendingRecommendationAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Reply = Reply };
            var job = Job(agent, seed.CaseWorkflowGuid);

            try
            {
                await job.RunAsync();
                await seed.CreateNoteAsync(fx.Seed.UserWithPermission, text: "Called the customer.");
                agent.Reply = "{\"outcome\":\"notconfirmed\",\"reason\":\"Customer explained.\"}";
                await job.RunAsync();

                await using var dbContext = fx.GetDbContext();
                // ReSharper disable once AccessToDisposedClosure
                var runs = await dbContext.CaseAgentRun.Where(w => w.CaseId == seed.CaseId).OrderBy(w => w.Id)
                    .ToListAsync();

                runs.Select(r => (r.StateId, r.RecommendedOutcomeId)).Should().Equal(
                    ((short)CaseAgentRunState.Superseded, 1), ((short)CaseAgentRunState.Pending, 2));
            }
            finally
            {
                await CleanAsync(seed.CaseId);
            }
        }

        [Fact]
        public async Task AnUnusableOrSilentAgentWritesNothingAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);

            await Job(new FakeCaseNarrativeAgent { Reply = "I cannot say." }, seed.CaseWorkflowGuid).RunAsync();
            await Job(new FakeCaseNarrativeAgent { Silent = true }, seed.CaseWorkflowGuid).RunAsync();

            await using var dbContext = fx.GetDbContext();
            (await dbContext.CaseAgentRun.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);
        }

        [Fact]
        public async Task ATurnCancelledByTheProviderIsSteppedOverAndTheCycleGoesOnToTheNextCaseAsync()
        {
            await using var cancelled = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            await using var answered = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent
                { Reply = Reply, CancelWhenContextContains = cancelled.CaseKeyValue };

            try
            {
                var written = await Job(agent, cancelled.CaseWorkflowGuid, answered.CaseWorkflowGuid).RunAsync();

                written.Should().Be(1);
                // ReSharper disable once AccessToDisposedClosure
                agent.Calls.Should().Contain(c => c.PageContext.Contains(cancelled.CaseKeyValue));

                await using var dbContext = fx.GetDbContext();
                (await dbContext.CaseAgentRun.AnyAsync(w => w.CaseId == cancelled.CaseId)).Should().BeFalse();
                (await dbContext.CaseAgentRun.CountAsync(w => w.CaseId == answered.CaseId)).Should().Be(1);
            }
            finally
            {
                await CleanAsync(cancelled.CaseId);
                await CleanAsync(answered.CaseId);
            }
        }

        [Fact]
        public async Task AnAnswerFromATurnInWhichARunFailedStoresNothingHoweverWellFormedItIsAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            const string ungrounded =
                "{\"outcome\":\"inconclusive\",\"reason\":\"No case facts could be retrieved.\",\"evidence\":[]}";

            var agent = new FakeCaseNarrativeAgent { Reply = ungrounded, Incomplete = true };

            try
            {
                var written = await Job(agent, seed.CaseWorkflowGuid).RunAsync();

                written.Should().Be(0);
                // ReSharper disable once AccessToDisposedClosure
                agent.Calls.Should().ContainSingle(c => c.PageContext.Contains(seed.CaseKeyValue));

                await using (var dbContext = fx.GetDbContext())
                {
                    (await dbContext.CaseAgentRun.AnyAsync(w => w.CaseId == seed.CaseId)).Should().BeFalse();
                    (await dbContext.CaseEvent.AnyAsync(w => w.CaseId == seed.CaseId && w.CaseEventTypeId == 29))
                        .Should().BeFalse();
                }

                agent.Reply = Reply;
                agent.Incomplete = false;

                (await Job(agent, seed.CaseWorkflowGuid).RunAsync()).Should()
                    .Be(1, "the case is tried again next cycle");
            }
            finally
            {
                await CleanAsync(seed.CaseId);
            }
        }

        [Fact]
        public async Task AFailedTriageIsNotAskedAgainUntilTheBackOffPassesAndEveryAttemptCountsTowardTheMaximumAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            var agent = new FakeCaseNarrativeAgent { Silent = true };
            var clock = DateTime.UtcNow;
            // ReSharper disable once AccessToModifiedClosure
            var job = JobWith(agent, "1", new AttemptBackoff(clock: () => clock), seed.CaseWorkflowGuid);

            try
            {
                await job.RunAsync();
                // ReSharper disable once AccessToDisposedClosure
                agent.Calls.Should().ContainSingle(c => c.PageContext.Contains(seed.CaseKeyValue));

                var asked = agent.Calls.Count;
                agent.Silent = false;
                agent.Reply = Reply;
                await job.RunAsync();
                agent.Calls.Should().HaveCount(asked, "a failed attempt is not repeated every sweep");

                clock = clock.AddHours(25);
                (await job.RunAsync()).Should().Be(1);
            }
            finally
            {
                await CleanAsync(seed.CaseId);
            }
        }

        [Fact]
        public async Task AStoppingHostStillEndsTheCycleAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission);
            using var stopping = new CancellationTokenSource();
            await stopping.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            var run = async () => await Job(new FakeCaseNarrativeAgent { Reply = Reply }, seed.CaseWorkflowGuid)
                // ReSharper disable once AccessToDisposedClosure
                .RunAsync(stopping.Token);

            await run.Should().ThrowAsync<OperationCanceledException>();

            await using var dbContext = fx.GetDbContext();
            // ReSharper disable once MethodSupportsCancellation
            (await dbContext.CaseAgentRun.AnyAsync(w => w.CaseId == seed.CaseId)).Should().BeFalse();
        }
    }
}