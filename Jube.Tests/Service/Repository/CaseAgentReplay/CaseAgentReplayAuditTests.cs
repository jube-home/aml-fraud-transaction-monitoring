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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Jube.Service.Exceptions.Repository.CaseAgentReplay;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseAgentReplay;
using Jube.Service.Query.CaseTriage;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseAgentReplay;
using Jube.Test.CaseRisk;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using Jube.Test.CaseRisk.Models;

namespace Jube.Test.Service.Repository.CaseAgentReplay
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseAgentReplayAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly CaseRiskSeeder seeder = new(fx);
        private readonly string key = "K-" + Guid.NewGuid().ToString("N")[..10];
        private readonly List<Guid> replays = [];

        private string User => fx.Seed.UserWithPermission;

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var results = await dbContext.CaseAgentReplayResult.Where(w => replays.Contains(w.ReplayGuid))
                .Select(s => s.Id).ToListAsync();

            await dbContext.CaseAgentReplayResultNote.Where(w => results.Contains(w.CaseAgentReplayResultId))
                .DeleteAsync();

            await dbContext.CaseAgentReplayResult.Where(w => replays.Contains(w.ReplayGuid)).DeleteAsync();
            await dbContext.CaseAgentReplay.Where(w => replays.Contains(w.Guid)).DeleteAsync();
            await seeder.CleanAsync(dbContext);
        }

        private static Task<CaseAgentReplayService> BuildAsync(DbContext dbContext, string user,
            ReplayThresholds? thresholds = null) =>
            CaseAgentReplayService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                thresholds: thresholds);

        private async Task<Guid> StartAsync(CaseAgentReplayService service, string? prompt = null)
        {
            var guid = await service.StartAsync(new CaseAgentReplayRequestDto
            {
                FromDate = DateTime.UtcNow.AddDays(-10), ToDate = DateTime.UtcNow, MaximumCases = 10,
                AsOfMinutes = 30, Prompt = prompt
            });

            replays.Add(guid);

            return guid;
        }

        private static Task CompleteAsync(DbContext dbContext, Guid replay)
        {
            return dbContext.CaseAgentReplay.Where(w => w.Guid == replay)
                .Set(s => s.StatusId, (short)CaseAgentReplayStatus.Completed)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync();
        }

        private static Task<long> AddAsync(DbContext dbContext, Guid replay, int caseId, short human,
            short? recommended, string? rationale = null, string? evidence = null)
        {
            return dbContext.InsertWithInt64IdentityAsync(new CaseAgentReplayResult
            {
                ReplayGuid = replay, CaseId = caseId, HumanOutcomeId = human, RecommendedOutcomeId = recommended,
                AsOfDate = DateTime.UtcNow, Rationale = rationale, Evidence = evidence
            });
        }

        private async Task<(CaseRiskSeeded Workflow, int Confirmed, int NotConfirmed)> SeedCasesAsync(
            DbContext dbContext, bool grant = true)
        {
            var workflow = await seeder.SeedWorkflowAsync(dbContext);

            if (grant)
            {
                await seeder.GrantAsync(dbContext, workflow, User);
            }

            var confirmed = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Confirmed, 3, key);
            var notConfirmed = await seeder.SeedCaseAsync(dbContext, workflow, workflow.NotConfirmed, 3, key);

            return (workflow, confirmed, notConfirmed);
        }

        [Fact]
        public async Task TheResultsCarryTheCaseTheVerdictAndWhatTheModelWroteAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, notConfirmed) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service, "A prompt under test.");

            await AddAsync(dbContext, replay, confirmed, 1, 2, "An ordinary payment.",
                "[\"amount 12.50\",\"no notes\"]");
            await AddAsync(dbContext, replay, notConfirmed, 2, null);
            await CompleteAsync(dbContext, replay);

            var found = await service.ResultsAsync(replay);

            found.Withheld.Should().Be(0);
            found.Results.Select(r => r.CaseId).Should().Equal(new[] { confirmed, notConfirmed }.Order());

            var missed = found.Results.Single(r => r.CaseId == confirmed);
            (missed.VerdictId, missed.HumanOutcomeId, missed.RecommendedOutcomeId).Should()
                .Be(((int)CaseAgentReplayVerdict.MissedRisk, 1, 2));
            (missed.CaseKey, missed.CaseKeyValue, missed.Rationale).Should()
                .Be(("AccountId", key, "An ordinary payment."));
            missed.Evidence.Should().Equal("amount 12.50", "no notes");
            missed.CaseWorkflowName.Should().NotBeNullOrEmpty();
            (missed.DispositionId, missed.Notes).Should().Be((null, 0));

            var unusable = found.Results.Single(r => r.CaseId == notConfirmed);
            (unusable.VerdictId, unusable.Rationale).Should().Be(((int)CaseAgentReplayVerdict.Unusable, null));
            unusable.Evidence.Should().BeEmpty();

            (found.Replay!.Prompt, found.Replay.BuiltInPrompt, found.Replay.MaximumCases).Should()
                .Be(("A prompt under test.", false, 10));
            found.Replay.CompletedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task EvidenceThatIsNotAListIsShownAsNoneAndABuiltInPromptIsShownInFullAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, _) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service);
            await AddAsync(dbContext, replay, confirmed, 1, 1, "Fine.", "{not json");

            var found = await service.ResultsAsync(replay);

            found.Results.Single().Evidence.Should().BeEmpty();
            (found.Replay!.Prompt, found.Replay.BuiltInPrompt).Should().Be((CaseTriagePrompt.Replay, true));
            found.Replay.Recommendations.Should().BeEmpty();
        }

        [Fact]
        public async Task ResultsOfAWorkflowTheCallerCannotAccessAreWithheldAndCannotBeAuditedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, open, _) = await SeedCasesAsync(dbContext);
            var (_, hidden, _) = await SeedCasesAsync(dbContext, false);
            var replay = await StartAsync(service);
            await AddAsync(dbContext, replay, open, 1, 1);
            var withheld = await AddAsync(dbContext, replay, hidden, 1, 2, "Hidden reasoning.");

            var found = await service.ResultsAsync(replay);

            found.Results.Select(r => r.CaseId).Should().Equal(open);
            found.Withheld.Should().Be(1);

            await ((Func<Task>)(() => service.NotesAsync(withheld))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() =>
                    service.AddNoteAsync(new CaseAgentReplayNoteRequestDto { ResultId = withheld, Note = "x" })))
                .Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.SetDispositionAsync(new CaseAgentReplayDispositionRequestDto
                    { ResultId = withheld, DispositionId = 1 })))
                .Should().ThrowAsync<NotFoundException>();

            (await dbContext.CaseAgentReplayResult.SingleAsync(w => w.Id == withheld)).DispositionId.Should().BeNull();
        }

        [Fact]
        public async Task ADispositionIsRecordedWithItsAuthorCanBeChangedAndMovesTheAuditCountsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, notConfirmed) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service);
            var missed = await AddAsync(dbContext, replay, confirmed, 1, 2);
            await AddAsync(dbContext, replay, notConfirmed, 2, 2);
            await CompleteAsync(dbContext, replay);

            var before = await service.GetAsync(replay);
            (before.Audited, before.AwaitingAudit).Should().Be((0, 1));
            before.Recommendations.Select(r => r.RecommendationId).Should()
                .Contain((int)CaseAgentReplayRecommendation.AuditOutstanding)
                .And.NotContain((int)CaseAgentReplayRecommendation.AnalystQuestioned);

            var set = await service.SetDispositionAsync(new CaseAgentReplayDispositionRequestDto
                { ResultId = missed, DispositionId = (int)CaseAgentReplayDisposition.AgentRight });

            (set.DispositionId, set.DispositionUser).Should().Be(((int)CaseAgentReplayDisposition.AgentRight, User));
            set.DispositionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

            var after = await service.GetAsync(replay);
            (after.Audited, after.AwaitingAudit).Should().Be((1, 0));
            after.Recommendations.Select(r => r.RecommendationId).Should()
                .Contain((int)CaseAgentReplayRecommendation.AnalystQuestioned)
                .And.NotContain((int)CaseAgentReplayRecommendation.AuditOutstanding);

            var changed = await service.SetDispositionAsync(new CaseAgentReplayDispositionRequestDto
                { ResultId = missed, DispositionId = (int)CaseAgentReplayDisposition.AnalystRight });

            changed.DispositionId.Should().Be((int)CaseAgentReplayDisposition.AnalystRight);
            (await service.GetAsync(replay)).Recommendations.Select(r => r.RecommendationId).Should()
                .NotContain((int)CaseAgentReplayRecommendation.AnalystQuestioned);
        }

        [Fact]
        public async Task AResultTakesAnyNumberOfNotesInTheOrderWrittenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, _) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service);
            var result = await AddAsync(dbContext, replay, confirmed, 1, 2);

            var first = await service.AddNoteAsync(new CaseAgentReplayNoteRequestDto
                { ResultId = result, Note = "  First look.  " });
            await service.AddNoteAsync(new CaseAgentReplayNoteRequestDto { ResultId = result, Note = "Second look." });

            (first.Note, first.CreatedUser).Should().Be(("First look.", User));
            first.Id.Should().BePositive();

            var notes = await service.NotesAsync(result);
            notes.Select(n => n.Note).Should().Equal("First look.", "Second look.");
            notes.Should().OnlyContain(n => n.CreatedUser == User);
            (await service.ResultsAsync(replay)).Results.Single().Notes.Should().Be(2);
        }

        [Fact]
        public async Task BadDispositionsNotesAndUnknownResultsAreRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, _) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service);
            var result = await AddAsync(dbContext, replay, confirmed, 1, 2);

            foreach (var disposition in new[] { 0, 4, -1 })
            {
                await ((Func<Task>)(() => service.SetDispositionAsync(new CaseAgentReplayDispositionRequestDto
                    { ResultId = result, DispositionId = disposition }))).Should().ThrowAsync<DtoValidationException>();
            }

            foreach (var note in new[] { null, "", "   ", new string('x', CaseAgentReplayService.MaximumNote + 1) })
            {
                await ((Func<Task>)(() => service.AddNoteAsync(new CaseAgentReplayNoteRequestDto
                    { ResultId = result, Note = note }))).Should().ThrowAsync<DtoValidationException>();
            }

            await service.AddNoteAsync(new CaseAgentReplayNoteRequestDto
                { ResultId = result, Note = new string('x', CaseAgentReplayService.MaximumNote) });

            await ((Func<Task>)(() => service.SetDispositionAsync(null))).Should().ThrowAsync<ArgumentNullException>();
            await ((Func<Task>)(() => service.AddNoteAsync(null))).Should().ThrowAsync<ArgumentNullException>();
            await ((Func<Task>)(() => service.NotesAsync(long.MaxValue))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.ResultsAsync(Guid.NewGuid()))).Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task PermissionAndTenantAreEnforcedOnResultsDispositionsAndNotesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, _) = await SeedCasesAsync(dbContext);
            var replay = await StartAsync(service);
            var result = await AddAsync(dbContext, replay, confirmed, 1, 2);
            var disposition = new CaseAgentReplayDispositionRequestDto { ResultId = result, DispositionId = 1 };
            var note = new CaseAgentReplayNoteRequestDto { ResultId = result, Note = "x" };

            var without = await BuildAsync(dbContext, fx.Seed.UserWithoutPermission);
            await ((Func<Task>)(() => without.ResultsAsync(replay))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => without.NotesAsync(result))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => without.SetDispositionAsync(disposition))).Should()
                .ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => without.AddNoteAsync(note))).Should().ThrowAsync<ForbiddenException>();

            var other = await BuildAsync(dbContext, fx.Seed.UserTenantB);
            await ((Func<Task>)(() => other.ResultsAsync(replay))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => other.NotesAsync(result))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => other.SetDispositionAsync(disposition))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => other.AddNoteAsync(note))).Should().ThrowAsync<NotFoundException>();

            (await dbContext.CaseAgentReplayResult.SingleAsync(w => w.Id == result)).DispositionId.Should().BeNull();
            (await dbContext.CaseAgentReplayResultNote.CountAsync(w => w.CaseAgentReplayResultId == result)).Should()
                .Be(0);
        }

        [Fact]
        public async Task TheRecommendationsFollowTheThresholdsTheServiceWasGivenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, confirmed, notConfirmed) = await SeedCasesAsync(dbContext);
            var strict = await BuildAsync(dbContext, User);
            var replay = await StartAsync(strict);
            await AddAsync(dbContext, replay, confirmed, 1, 1);
            await AddAsync(dbContext, replay, notConfirmed, 2, 2);
            await CompleteAsync(dbContext, replay);

            var found = (await strict.GetAsync(replay)).Recommendations.Single();
            (found.RecommendationId, found.Cases, found.Value, found.Threshold).Should()
                .Be(((int)CaseAgentReplayRecommendation.TooFewScored, 2, 2d, 30d));

            var lenient = await BuildAsync(dbContext, User, ReplayThresholds.Default with { MinimumScored = 2 });

            (await lenient.GetAsync(replay)).Recommendations.Single().RecommendationId.Should()
                .Be((int)CaseAgentReplayRecommendation.WithinThresholds);
        }

        [Fact]
        public async Task ComparingListsTheCasesTheTwoAnsweredDifferentlyThatTheCallerCanSeeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildAsync(dbContext, User);
            var (_, confirmed, notConfirmed) = await SeedCasesAsync(dbContext);
            var (_, hidden, _) = await SeedCasesAsync(dbContext, false);
            var first = await StartAsync(service);
            var second = await StartAsync(service);

            var firstResult = await AddAsync(dbContext, first, confirmed, 1, 2);
            await AddAsync(dbContext, first, notConfirmed, 2, 2);
            await AddAsync(dbContext, first, hidden, 1, 2);
            var secondResult = await AddAsync(dbContext, second, confirmed, 1, 1);
            await AddAsync(dbContext, second, notConfirmed, 2, 2);
            await AddAsync(dbContext, second, hidden, 1, 1);

            var comparison = await service.CompareAsync(first, second);

            (comparison.CommonCases, comparison.SameRecommendation).Should().Be((3, 1));

            var difference = comparison.Differences.Single();
            (difference.CaseId, difference.CaseKeyValue, difference.HumanOutcomeId, difference.FirstOutcomeId,
                    difference.SecondOutcomeId, difference.FirstResultId, difference.SecondResultId).Should()
                .Be((confirmed, key, 1, 2, 1, firstResult, secondResult));
        }
    }
}