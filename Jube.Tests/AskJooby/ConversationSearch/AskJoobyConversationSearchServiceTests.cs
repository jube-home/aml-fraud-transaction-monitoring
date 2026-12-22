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
using System.IO.Compression;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.ListAskJoobyConversationsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Query.AskJoobyConversationSearch;
using Jube.Service.Query.AskJoobyConversationSearch.Models;
using Jube.Service.Exceptions.Query.AskJoobyConversationSearch;
using Jube.Service.Reactivity;
using Jube.Test.AskJooby.RunMonitor;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Jube.Data.Helpers;

namespace Jube.Test.AskJooby.ConversationSearch
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyConversationSearchServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int Read = AskJoobyConversationSearchService.ReadPermission;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> conversations = [];
        private readonly List<int> started = [];
        private readonly List<DbContext> opened = [];
        private readonly RunMonitorSeed seed = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.AskJoobyMessage
                    .Where(w => conversations.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.AskJoobyConversation.Where(w => started.Contains(w.Id)).DeleteAsync();
            }

            await seed.DisposeAsync();
        }

        private Task<AskJoobyConversationSearchService> ServiceAsync(string user, TestLog? audit = null)
        {
            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return AskJoobyConversationSearchService.CreateAsync(context, user, TestLog.NoOp, localizers,
                audit ?? TestLog.NoOp);
        }

        private async Task<int> ConversationAsync(int tenant, string user, string? title = null,
            AskJoobyConversationOrigin? origin = AskJoobyConversationOrigin.User, DateTime? created = null,
            DateTime? updated = null, bool deleted = false, params string[] messages)
        {
            var id = await seed.ConversationAsync(tenant, user);
            conversations.Add(id);

            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyConversation.Where(w => w.Id == id)
                .Set(s => s.Title, title)
                .Set(s => s.OriginId, origin is null ? null : (byte?)origin)
                .Set(s => s.CreatedDate, created ?? DateTime.UtcNow)
                .Set(s => s.UpdatedDate, updated)
                .Set(s => s.Deleted, deleted ? (byte?)1 : null)
                .Set(s => s.DeletedDate, deleted ? DateTime.UtcNow : null)
                .Set(s => s.DeletedUser, deleted ? user : null)
                .UpdateAsync();

            var role = AskJoobyMessageRole.User;

            foreach (var message in messages)
            {
                await new AskJoobyMessageRepository(dbContext).InsertAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = id, RoleId = (byte)role, Content = message
                });

                role = role == AskJoobyMessageRole.User ? AskJoobyMessageRole.Assistant : AskJoobyMessageRole.User;
            }

            return id;
        }

        private async Task<List<ListAskJoobyConversationsQueryDto>> OwnAsync(int tenant, string user,
            string search = "", DateTime? beforeDate = null, int? beforeId = null, int take = 50)
        {
            await using var dbContext = fx.GetDbContext();

            return await new ListAskJoobyConversationsQuery(dbContext).ExecuteAsync(tenant, user,
                AskJoobyConversationSearchText.ToPrefixQuery(search), beforeDate, beforeId, take);
        }

        [Fact]
        public async Task APersonsOwnListLeavesOutEveryAutomatedConversationAndKeepsRowsFromBeforeTheOriginAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, AskJoobyPermissions.Access);

            var asked = await ConversationAsync(tenant, user, "asked");
            var before = await ConversationAsync(tenant, user, "before", null);
            var narrative =
                await ConversationAsync(tenant, user, "narrative", AskJoobyConversationOrigin.CaseNarrative);
            var triage = await ConversationAsync(tenant, user, "triage", AskJoobyConversationOrigin.CaseTriage);
            var step = await ConversationAsync(tenant, user, "step", AskJoobyConversationOrigin.ProcessStep);
            var gone = await ConversationAsync(tenant, user, "gone", deleted: true);

            var own = (await OwnAsync(tenant, user)).Select(s => s.Id).ToList();

            own.Should().BeEquivalentTo([asked, before]);
            own.Should().NotContain([narrative, triage, step, gone]);
        }

        [Fact]
        public async Task PagingByTheCursorReturnsEveryConversationOnceEvenWhenDatesTieAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var start = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Unspecified);
            var expected = new List<int>();

            for (var i = 0; i < 23; i++)
            {
                // ReSharper disable once PossibleLossOfFraction
                expected.Add(await ConversationAsync(tenant, user, $"c{i}", created: start.AddMinutes(i >> 2),
                    // ReSharper disable once PossibleLossOfFraction
                    updated: i % 3 == 0 ? start.AddHours(1).AddMinutes(Math.Floor(i / 6d)) : null));
            }

            var seen = new List<int>();
            DateTime? beforeDate = null;
            int? beforeId = null;

            while (true)
            {
                var page = await OwnAsync(tenant, user, beforeDate: beforeDate, beforeId: beforeId, take: 5);

                seen.AddRange(page.Select(s => s.Id));

                if (page.Count < 5)
                {
                    break;
                }

                beforeDate = page[^1].ActivityDate;
                beforeId = page[^1].Id;
            }

            seen.Should().OnlyHaveUniqueItems();
            seen.Should().BeEquivalentTo(expected);

            await using var dbContext = fx.GetDbContext();

            var order = (await dbContext.AskJoobyConversation.Where(w => expected.Contains(w.Id)).ToListAsync())
                .OrderByDescending(o => o.UpdatedDate ?? o.CreatedDate).ThenByDescending(o => o.Id)
                .Select(s => s.Id).ToList();

            seen.Should().Equal(order);
        }

        [Fact]
        public async Task SearchingAPersonsOwnListFindsWordsInTheTitleOrInWhatWasSaidAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var other = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var marker = "zq" + Guid.NewGuid().ToString("N")[..10];

            var byTitle = await ConversationAsync(tenant, user, $"Velocity {marker} rules");
            var byMessage = await ConversationAsync(tenant, user, "Unrelated", messages:
                ["How do I count things?", $"Use the {marker} counter with a one day window."]);
            var neither = await ConversationAsync(tenant, user, "Something else", messages: ["Nothing to see."]);
            var notMine = await ConversationAsync(tenant, other, $"Their {marker}", messages: [$"{marker} again"]);

            var found = (await OwnAsync(tenant, user, marker)).Select(s => s.Id).ToList();

            found.Should().BeEquivalentTo([byTitle, byMessage]);
            found.Should().NotContain([neither, notMine]);

            (await OwnAsync(tenant, user, marker[..8])).Select(s => s.Id).Should()
                .BeEquivalentTo([byTitle, byMessage], "the last word matches as it is being typed");

            (await OwnAsync(tenant, user, $"{marker} window")).Select(s => s.Id).Should().Equal(byMessage);
        }

        private Task<AskJoobyConversationService> ChatAsync(string user)
        {
            var context = fx.GetDbContext();
            opened.Add(context);

            return AskJoobyConversationService.CreateAsync(context, user, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), new ScriptedModelClient((_, _) => new ScriptStep.Text("unused")), null);
        }

        [Fact]
        public async Task
            AConversationAPersonStartsIsStampedUserAndOneAJobStartsCarriesItsOriginAndStaysOutOfTheListAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var chat = await ChatAsync(user);

            var asked = await chat.CreateConversationAsync();
            var narrative = await chat.CreateAutomatedConversationAsync(AskJoobyConversationOrigin.CaseNarrative);
            var triage = await chat.CreateAutomatedConversationAsync(AskJoobyConversationOrigin.CaseTriage);
            var step = await chat.CreateAutomatedConversationAsync(AskJoobyConversationOrigin.ProcessStep);

            started.AddRange([asked.Id, narrative.Id, triage.Id, step.Id]);

            await using var dbContext = fx.GetDbContext();

            var origins = await dbContext.AskJoobyConversation.Where(w => started.Contains(w.Id))
                .ToDictionaryAsync(k => k.Id, v => v.OriginId);

            origins[asked.Id].Should().Be((byte)AskJoobyConversationOrigin.User);
            origins[narrative.Id].Should().Be((byte)AskJoobyConversationOrigin.CaseNarrative);
            origins[triage.Id].Should().Be((byte)AskJoobyConversationOrigin.CaseTriage);
            origins[step.Id].Should().Be((byte)AskJoobyConversationOrigin.ProcessStep);

            (await chat.ListConversationPageAsync(null)).Rows.Select(s => s.Id).Should().Equal(asked.Id);
            (await chat.ListConversationsAsync(null)).Select(s => s.Id).Should().Equal(asked.Id);

            (await chat.GetMessagesAsync(narrative.Id)).Should().BeEmpty(
                "the job that started an automated conversation still reads and writes it as its owner");
        }

        [Fact]
        public async Task ThePagedListHandsOutACursorThatCarriesOnAndRefusesOneItDidNotMakeAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var start = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Unspecified);
            var ids = new List<int>();

            for (var i = 0; i < 5; i++)
            {
                ids.Add(await ConversationAsync(tenant, user, $"c{i}", created: start.AddMinutes(i)));
            }

            var chat = await ChatAsync(user);
            var first = await chat.ListConversationPageAsync(null, 2);
            var second = await chat.ListConversationPageAsync(null, 2, first.NextCursor);
            var third = await chat.ListConversationPageAsync(null, 2, second.NextCursor);

            first.HasMore.Should().BeTrue();
            third.HasMore.Should().BeFalse();
            third.NextCursor.Should().BeNull();

            first.Rows.Concat(second.Rows).Concat(third.Rows).Select(s => s.Id).Should()
                .Equal(ids.OrderByDescending(o => o));

            (await chat.ListConversationsAsync(null, 2, first.Rows[^1].Id)).Select(s => s.Id).Should()
                .Equal(second.Rows.Select(s => s.Id));

            (await chat.ListConversationPageAsync("?!")).Rows.Should().BeEmpty();

            await ((Func<Task>)(() => chat.ListConversationPageAsync(null, 2, "'; DROP TABLE x; --"))).Should()
                .ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.DtoValidationException>();

            await ((Func<Task>)(() => chat.ListConversationPageAsync(new string('x', 201)))).Should()
                .ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.DtoValidationException>();
        }

        [Fact]
        public async Task WithoutThePermissionEveryOperationIsForbiddenAndAnAnonymousCallerIsNotAuthenticatedAsync()
        {
            var tenant = await seed.TenantAsync();
            var none = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var id = await ConversationAsync(tenant, none, "mine");

            var denied = await ServiceAsync(none);

            await ((Func<Task>)(() => denied.ListAsync(null))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetAsync(id))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetTranscriptAsync(id))).Should().ThrowAsync<ForbiddenException>();
            await ((Func<Task>)(() => denied.GetAuditAsync(id, localizers, new NullServiceChangeBus())))
                .Should().ThrowAsync<ForbiddenException>();

            var anonymous = () => ServiceAsync("");

            await anonymous.Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task AUserAndALandlordSearchOnlyTheTenantSwitchedIntoAsync()
        {
            var a = await seed.TenantAsync();
            var b = await seed.TenantAsync();
            var l = await seed.TenantAsync(true);
            var adminA = await seed.UserAsync(a, Read);
            var personA = await seed.UserAsync(a, AskJoobyPermissions.Access);
            var personB = await seed.UserAsync(b, AskJoobyPermissions.Access);
            var landlord = await seed.UserAsync(l, Read);

            var inA = await ConversationAsync(a, personA, "in a", messages: ["question", "answer"]);
            var inB = await ConversationAsync(b, personB, "in b");

            var own = await (await ServiceAsync(adminA)).ListAsync(null);

            own.Rows.Select(s => s.Id).Should().Equal(inA);
            own.Landlord.Should().BeFalse();
            own.Rows[0].CreatedUser.Should().Be(personA);
            own.Rows[0].Messages.Should().Be(2);
            own.Rows[0].Origin.Should().Be("User");
            own.Rows[0].Excerpt.Should().Be("question");

            (await (await ServiceAsync(landlord)).ListAsync(null)).Rows.Should().BeEmpty();

            var service = await ServiceAsync(adminA);

            await ((Func<Task>)(() => service.GetAsync(inB))).Should().ThrowAsync<NotFoundException>();
            await ((Func<Task>)(() => service.GetTranscriptAsync(inB))).Should().ThrowAsync<NotFoundException>();

            await ((Func<Task>)(async () => await (await ServiceAsync(landlord)).GetAsync(inB)))
                .Should().ThrowAsync<NotFoundException>();

            await using (var switching = fx.GetDbContext())
            {
                await switching.UserInTenant.Where(w => w.User == landlord)
                    .Set(s => s.TenantRegistryId, b).UpdateAsync();
            }

            (await (await ServiceAsync(landlord)).GetAsync(inB)).Summary.Id.Should().Be(inB);
        }

        [Fact]
        public async Task OnlyALandlordDownloadsTheTechnicalAuditOfAnotherUsersConversationEvenWhenDeletedAsync()
        {
            var tenant = await seed.TenantAsync();
            var l = await seed.TenantAsync(true);
            var admin = await seed.UserAsync(tenant, Read);
            var alice = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var landlord = await seed.UserAsync(l, Read);

            var id = await ConversationAsync(tenant, alice, "Audited chat", deleted: true,
                messages: ["Audit question", "Audit answer"]);

            var service = await ServiceAsync(admin);

            await ((Func<Task>)(() => service.GetAuditAsync(id, localizers, new NullServiceChangeBus())))
                .Should().ThrowAsync<ForbiddenException>();

            var audit = new TestLog();

            await using (var switching = fx.GetDbContext())
            {
                await switching.UserInTenant.Where(w => w.User == landlord)
                    .Set(s => s.TenantRegistryId, tenant).UpdateAsync();
            }

            var (zip, fileName) = await (await ServiceAsync(landlord, audit))
                .GetAuditAsync(id, localizers, new NullServiceChangeBus());

            fileName.Should().EndWith(".zip");

            await using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
            using var reader = new StreamReader(await archive.GetEntry("technical-log.md")!.OpenAsync());

            (await reader.ReadToEndAsync()).Should().Contain("Audit question").And.Contain("Audit answer");
            audit.Entries.Select(s => s.Message).Should().Contain(m => m.Contains("op=Audit"));
        }

        [Fact]
        public async Task AUserReadsTheSummaryOfTheirOwnConversationAndNobodyElsesAsync()
        {
            var tenant = await seed.TenantAsync();
            var alice = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var bob = await seed.UserAsync(tenant, AskJoobyPermissions.Access);

            var id = await ConversationAsync(tenant, alice, "Mine", messages: ["question", "answer"]);

            var own = await ChatAsync(alice);
            var summary = await own.GetSummaryAsync(id);

            summary.Id.Should().Be(id);
            summary.Messages.Should().Be(2);
            summary.Origin.Should().Be("User");

            var colleague = await ChatAsync(bob);


            await ((Func<Task>)(() => colleague.GetSummaryAsync(id))).Should()
                .ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.NotFoundException>();
        }

        [Fact]
        public async Task EachFilterNarrowsTheSearchAndDeletedConversationsAreFoundOnlyWhenAskedForAsync()
        {
            var tenant = await seed.TenantAsync();
            var admin = await seed.UserAsync(tenant, Read);
            var alice = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var job = await seed.UserAsync(tenant, AskJoobyPermissions.Access);
            var marker = "zq" + Guid.NewGuid().ToString("N")[..10];
            var early = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);

            var asked = await ConversationAsync(tenant, alice, "Asked", created: early,
                messages: ["What is a velocity rule?", $"A velocity rule counts {marker} events in a window."]);
            var narrative = await ConversationAsync(tenant, job, "Narrative", AskJoobyConversationOrigin.CaseNarrative,
                early.AddDays(10));
            var triage = await ConversationAsync(tenant, job, "Triage", AskJoobyConversationOrigin.CaseTriage,
                early.AddDays(20));
            var step = await ConversationAsync(tenant, job, "Step", AskJoobyConversationOrigin.ProcessStep,
                early.AddDays(30));
            var gone = await ConversationAsync(tenant, alice, $"Gone {marker}", created: early.AddDays(40),
                deleted: true);

            var flaggedRun = await seed.RunAsync(tenant, alice, "general", "q", AskJoobyRunStatus.Completed, early,
                conversation: asked);

            await seed.EventAsync(tenant, flaggedRun, AskJoobyTurnEventKind.UserFlag, "{}", alice, early);
            await seed.GuardAsync(tenant, triage, "rule", early);

            var service = await ServiceAsync(admin);

            (await IdsAsync(new AskJoobyConversationSearchFilter())).Should().Equal(step, triage, narrative, asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(State: "Deleted"))).Should().Equal(gone);
            (await IdsAsync(new AskJoobyConversationSearchFilter(State: "Both"))).Should()
                .Equal(gone, step, triage, narrative, asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Origin: "CaseNarrative"))).Should().Equal(narrative);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Origin: "CaseTriage"))).Should().Equal(triage);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Origin: "ProcessStep"))).Should().Equal(step);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Origin: "User"))).Should().Equal(asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(User: alice.ToUpperInvariant()))).Should()
                .Equal(asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(User: "askjooby"))).Should()
                .Equal(step, triage, narrative);
            (await IdsAsync(new AskJoobyConversationSearchFilter(User: job))).Should()
                .BeEmpty("a conversation a job started belongs to AskJooby, not to the user the job ran as");

            var automatic = (await service.ListAsync(new AskJoobyConversationSearchFilter(Origin: "CaseNarrative")))
                .Rows.Single();

            automatic.CreatedUser.Should().Be(AskJoobyConversationSearchService.AutomatedUser);
            automatic.RunAsUser.Should().Be(job);
            (await IdsAsync(new AskJoobyConversationSearchFilter(From: early.AddDays(5), To: early.AddDays(25))))
                .Should().Equal(triage, narrative);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Flagged: true))).Should().Equal(asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(GuardRejected: true))).Should().Equal(triage);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Text: marker))).Should().Equal(asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Text: marker, State: "Both"))).Should()
                .Equal(gone, asked);
            (await IdsAsync(new AskJoobyConversationSearchFilter(Text: "?!"))).Should().BeEmpty();

            var matched = (await service.ListAsync(new AskJoobyConversationSearchFilter(Text: marker))).Rows.Single();

            matched.Excerpt.Should().Contain($"[[{marker}]]");
            matched.CreatedUser.Should().Be(alice);
            matched.RunAsUser.Should().BeNull();
            matched.Flagged.Should().BeTrue();
            matched.Turns.Should().Be(1);

            var deleted =
                (await service.ListAsync(new AskJoobyConversationSearchFilter(State: "Deleted"))).Rows.Single();

            deleted.Deleted.Should().BeTrue();
            deleted.DeletedUser.Should().Be(alice);
            deleted.DeletedDate.Should().NotBeNull();

            return;

            async Task<List<int>> IdsAsync(AskJoobyConversationSearchFilter filter)
            {
                return [.. (await service.ListAsync(filter)).Rows.Select(s => s.Id)];
            }
        }

        [Theory]
        [InlineData("Origin")]
        [InlineData("State")]
        [InlineData("Period")]
        [InlineData("Text")]
        public async Task AFilterValueThatIsNotRecognisedIsRefusedAsync(string which)
        {
            var tenant = await seed.TenantAsync();
            var service = await ServiceAsync(await seed.UserAsync(tenant, Read));
            var now = DateTime.UtcNow;

            var filter = which switch
            {
                "Origin" => new AskJoobyConversationSearchFilter(Origin: "Robot"),
                "State" => new AskJoobyConversationSearchFilter(State: "Purged"),
                "Period" => new AskJoobyConversationSearchFilter(From: now, To: now.AddDays(-1)),
                _ => new AskJoobyConversationSearchFilter(
                    Text: new string('x', AskJoobyConversationSearchService.MaximumTextCharacters + 1))
            };

            await ((Func<Task>)(() => service.ListAsync(filter))).Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task PagesAreCutAtThePageSizeAndTheCursorCarriesOnWithoutRepeatingAsync()
        {
            var tenant = await seed.TenantAsync();
            var admin = await seed.UserAsync(tenant, Read);
            var ids = new List<int>();

            for (var i = 0; i < 7; i++)
            {
                ids.Add(await ConversationAsync(tenant, admin, $"c{i}"));
            }

            var service = await ServiceAsync(admin);
            var first = await service.ListAsync(new AskJoobyConversationSearchFilter(PageSize: 3));
            var second =
                await service.ListAsync(new AskJoobyConversationSearchFilter(PageSize: 3, AfterId: first.NextAfterId));
            var third = await service.ListAsync(
                new AskJoobyConversationSearchFilter(PageSize: 3, AfterId: second.NextAfterId));

            first.HasMore.Should().BeTrue();
            second.HasMore.Should().BeTrue();
            third.HasMore.Should().BeFalse();
            third.NextAfterId.Should().BeNull();

            first.Rows.Concat(second.Rows).Concat(third.Rows).Select(s => s.Id).Should()
                .Equal(ids.OrderByDescending(o => o));
        }

        [Fact]
        public async Task OpeningAConversationReturnsItsWholeTranscriptEvenWhenDeletedAndWritesAnAuditLineAsync()
        {
            var tenant = await seed.TenantAsync();
            var admin = await seed.UserAsync(tenant, Read);
            var alice = await seed.UserAsync(tenant, AskJoobyPermissions.Access);

            var id = await ConversationAsync(tenant, alice, "Deleted chat", deleted: true,
                messages: ["First question", "First answer", "Second question"]);

            var audit = new TestLog();
            var service = await ServiceAsync(admin, audit);

            (await service.ListAsync(new AskJoobyConversationSearchFilter(State: "Both"))).Rows.Should()
                .ContainSingle();
            audit.Entries.Should().BeEmpty("listing shows excerpts only and is not a transcript read");

            var detail = await service.GetAsync(id);

            detail.Summary.Deleted.Should().BeTrue();
            detail.Summary.CreatedUser.Should().Be(alice);
            detail.Entries.Select(s => s.Text).Should().Equal("First question", "First answer", "Second question");
            detail.Entries.Select(s => s.Role).Should().Equal("User", "Assistant", "User");

            var (markdown, fileName) = await service.GetTranscriptAsync(id);

            markdown.Should().Contain("First question").And.Contain("First answer");
            fileName.Should().EndWith(".md");

            var lines = audit.Entries.Select(s => s.Message).ToList();

            lines.Should().HaveCount(2);
            lines[0].Should().Contain("area=AskJoobyConversationSearch op=Get").And.Contain($"actor={admin}")
                .And.Contain($"entityId={id}").And.Contain($"owner={alice}").And.Contain("deleted=True");
            lines[1].Should().Contain("op=Transcript");

            await ((Func<Task>)(() => service.GetAsync(-1))).Should().ThrowAsync<NotFoundException>();
        }
    }
}