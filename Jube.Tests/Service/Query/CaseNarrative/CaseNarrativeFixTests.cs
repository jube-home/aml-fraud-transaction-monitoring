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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.CaseNote;
using Jube.Service.Exceptions.Repository.CaseNote;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.CaseNarrative.Models;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseNote;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Repository.CaseNote;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using JubeDynamicEnvironment = Jube.DynamicEnvironment.DynamicEnvironment;

namespace Jube.Test.Service.Query.CaseNarrative
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseNarrativeFixTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly EngineJsonSerializationHelper jsonSerializationHelper = new();

        private JubeDynamicEnvironment Environment() => TestDynamicEnvironment.Create(
            new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["CaseNarrativeUsers"] = fx.Seed.UserWithPermission,
                ["CaseNarrativeMaximumCases"] = "25"
            });

        private CaseNarrativeJob Job(FakeCaseNarrativeAgent agent) =>
            new(fx.ConnectionString, Environment(), agent, TestLog.NoOp);

        private Task<CaseNoteService> ServiceAsync(DbContext dbContext, string user)
        {
            return CaseNoteService.CreateAsync(dbContext, user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), Environment(), jsonSerializationHelper, TestLog.NoOp);
        }

        private async Task<(int First, int Second)> TwoVersionsAsync(CaseNoteSeed seed, FakeCaseNarrativeAgent agent)
        {
            var job = Job(agent);
            await job.RunNarrativesAsync();
            await seed.CreateNoteAsync(fx.Seed.UserWithPermission, text: "A new analyst fact.");
            agent.Reply = "Second narrative.";
            await job.RunNarrativesAsync();

            await using var dbContext = fx.GetDbContext();
            var ids = await dbContext.CaseNote.Where(w => w.CaseId == seed.CaseId && w.KindId == 2)
                .OrderBy(w => w.Version).Select(w => w.Id).ToListAsync();

            return (ids[0], ids[1]);
        }

        [Fact]
        public async Task AnAnalystCanFixANarrativeAndUnfixItAndEachIsAuditedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var (first, _) = await TwoVersionsAsync(seed, new FakeCaseNarrativeAgent());
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var fixedNote = await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto
                { Id = first, Fixed = true });

            fixedNote.FixedUser.Should().Be(fx.Seed.UserWithPermission);
            fixedNote.FixedDate.Should().NotBeNull();
            (await dbContext.CaseNote.SingleAsync(w => w.Id == first)).FixedDate.Should().NotBeNull();

            var unfixed = await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto
                { Id = first, Fixed = false });

            unfixed.FixedUser.Should().BeNull();
            (await dbContext.CaseNote.SingleAsync(w => w.Id == first)).FixedDate.Should().BeNull();

            // ReSharper disable once AccessToDisposedClosure
            var events = await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId)
                .OrderBy(w => w.Id).Select(w => w.CaseEventTypeId).ToListAsync();

            events.Should().Equal(CaseEventRepository.NarrativeFixedEventTypeId,
                CaseEventRepository.NarrativeUnfixedEventTypeId);

            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }

        [Fact]
        public async Task OnlyOneVersionOfACaseIsFixedAtATimeAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var (first, second) = await TwoVersionsAsync(seed, new FakeCaseNarrativeAgent());
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = first, Fixed = true });
            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = second, Fixed = true });

            // ReSharper disable once AccessToDisposedClosure
            var fixedIds = await dbContext.CaseNote.Where(w => w.CaseId == seed.CaseId && w.FixedDate != null)
                .Select(w => w.Id).ToListAsync();

            fixedIds.Should().Equal(second);
            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }

        [Fact]
        public async Task TheJobStepsOverAFixedNarrativeEvenWhenTheFactsChangeAndResumesOnUnfixAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var agent = new FakeCaseNarrativeAgent();
            var (_, second) = await TwoVersionsAsync(seed, agent);
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = second, Fixed = true });

            var calls = agent.Calls.Count;
            await seed.CreateNoteAsync(fx.Seed.UserWithPermission, text: "Yet another fact.");
            agent.Reply = "Third narrative.";
            await Job(agent).RunNarrativesAsync();

            agent.Calls.Count.Should().Be(calls);
            (await dbContext.CaseNote.CountAsync(w => w.CaseId == seed.CaseId && w.KindId == 2)).Should().Be(2);

            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = second, Fixed = false });
            await Job(agent).RunNarrativesAsync();

            (await dbContext.CaseNote.CountAsync(w => w.CaseId == seed.CaseId && w.KindId == 2)).Should().Be(3);
            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }

        [Fact]
        public async Task TheReportUsesTheFixedNarrativeWhenThereIsOneAndTheLatestOtherwiseAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var (first, second) = await TwoVersionsAsync(seed, new FakeCaseNarrativeAgent());
            await using var dbContext = fx.GetDbContext();
            var repository = new CaseNoteRepository(dbContext, fx.Seed.UserWithPermission);

            (await repository.GetNarrativeForReportByCaseIdAsync(seed.CaseId)).Id.Should().Be(second);

            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = first, Fixed = true });

            (await repository.GetNarrativeForReportByCaseIdAsync(seed.CaseId)).Id.Should().Be(first);
            (await repository.GetLastNarrativeByCaseIdAsync(seed.CaseId)).Id.Should().Be(second);
            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }

        [Fact]
        public async Task OnlyANarrativeCanBeFixedAndOnlyByAPersonWithTheCasePermissionAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var (first, _) = await TwoVersionsAsync(seed, new FakeCaseNarrativeAgent());
            var plain = await seed.CreateNoteAsync(fx.Seed.UserWithPermission);
            var nobody = await seed.CreateUserAsync(fx.Seed.UserWithPermission);
            await using var dbContext = fx.GetDbContext();

            var denied = await ServiceAsync(dbContext, nobody);
            await ((Func<Task>)(() =>
                    denied.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = first, Fixed = true })))
                .Should().ThrowAsync<ForbiddenException>();

            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await ((Func<Task>)(() =>
                    service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = plain, Fixed = true })))
                .Should().ThrowAsync<NotFoundException>();

            (await dbContext.CaseNote.CountAsync(w => w.CaseId == seed.CaseId && w.FixedDate != null)).Should().Be(0);
        }

        [Fact]
        public async Task ACaseLockedToSomeoneElseCannotHaveItsNarrativeFixedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var (first, _) = await TwoVersionsAsync(seed, new FakeCaseNarrativeAgent());
            var other = await seed.CreateUserAsync(fx.Seed.UserWithPermission, 1);
            await seed.LockToAsync(other);
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() =>
                    service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = first, Fixed = true })))
                .Should().ThrowAsync<CaseLockedException>();
        }

        [Fact]
        public async Task RefreshingWritesANewVersionEvenWhenTheFactsAreUnchangedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var agent = new FakeCaseNarrativeAgent();
            var job = Job(agent);
            await job.RunNarrativesAsync();
            agent.Reply = "Refreshed narrative.";

            var outcome = await job.RefreshCaseAsync(fx.Seed.UserWithPermission, seed.CaseId);

            outcome.Should().Be(CaseNarrativeRefreshOutcome.Written);
            await using var dbContext = fx.GetDbContext();
            // ReSharper disable once AccessToDisposedClosure
            var notes = await dbContext.CaseNote.Where(w => w.CaseId == seed.CaseId && w.KindId == 2)
                .OrderBy(w => w.Version).ToListAsync();

            notes.Select(w => w.Version).Should().Equal(1, 2);
            notes[1].Note.Should().Be("Refreshed narrative.");
        }

        [Fact]
        public async Task RefreshingIsRefusedForAFixedNarrativeAndWhenAskJoobyIsNotAvailableAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            var agent = new FakeCaseNarrativeAgent();
            var job = Job(agent);
            await job.RunNarrativesAsync();
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            // ReSharper disable once AccessToDisposedClosure
            var id = await dbContext.CaseNote.Where(w => w.CaseId == seed.CaseId).Select(w => w.Id).FirstAsync();
            await service.FixNarrativeAsync(new CaseNoteNarrativeFixRequestDto { Id = id, Fixed = true });

            (await job.RefreshCaseAsync(fx.Seed.UserWithPermission, seed.CaseId)).Should()
                .Be(CaseNarrativeRefreshOutcome.Fixed);

            agent.Available = false;

            (await job.RefreshCaseAsync(fx.Seed.UserWithPermission, seed.CaseId)).Should()
                .Be(CaseNarrativeRefreshOutcome.Unavailable);

            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }

        [Fact]
        public async Task ARefreshRequestIsAuditedAndRefusedWhenItCannotBeQueuedAsync()
        {
            await using var seed = await CaseNoteSeed.CreateAsync(fx, fx.Seed.UserWithPermission, true);
            await using var dbContext = fx.GetDbContext();
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            (await service.AuthoriseNarrativeRefreshAsync(seed.CaseId, false)).Should().Be("unavailable");
            (await dbContext.CaseEvent.CountAsync(w => w.CaseId == seed.CaseId)).Should().Be(0);

            (await service.AuthoriseNarrativeRefreshAsync(seed.CaseId, true)).Should().BeEmpty();

            // ReSharper disable once AccessToDisposedClosure
            (await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).Select(w => w.CaseEventTypeId).ToListAsync())
                .Should().Equal(CaseEventRepository.NarrativeRefreshRequestedEventTypeId);

            // ReSharper disable once AccessToDisposedClosure
            await dbContext.CaseEvent.Where(w => w.CaseId == seed.CaseId).DeleteAsync();
        }
    }
}