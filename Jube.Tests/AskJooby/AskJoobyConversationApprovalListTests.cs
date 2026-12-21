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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Security;
using Jube.AskJooby.Tools.Memory;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyConversationApprovalListTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdConversationIds = [];
        private readonly List<int> createdRunIds = [];
        private readonly List<int> createdRoleIds = [];
        private readonly List<int> createdTenantIds = [];
        private readonly List<string> createdUsers = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (createdRunIds.Count > 0)
            {
                await dbContext.AskJoobyToolCall.Where(w => createdRunIds.Contains(w.AskJoobyRunId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobyRun.Where(w => createdRunIds.Contains(w.Id)).DeleteAsync();
            }

            if (createdConversationIds.Count > 0)
            {
                await dbContext.AskJoobyConversation.Where(w => createdConversationIds.Contains(w.Id))
                    .DeleteAsync();
            }

            if (createdUsers.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => createdUsers.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => createdUsers.Contains(w.Name)).DeleteAsync();
            }

            if (createdRoleIds.Count > 0)
            {
                await dbContext.RoleRegistryPermission.Where(w => createdRoleIds.Contains(w.RoleRegistryId!.Value))
                    .DeleteAsync();

                await dbContext.RoleRegistry.Where(w => createdRoleIds.Contains(w.Id)).DeleteAsync();
            }

            if (createdTenantIds.Count > 0)
            {
                await dbContext.TenantRegistry.Where(w => createdTenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        [Fact]
        public async Task
            AReopenedConversationListsTheChangeStillWaitingForApprovalAndApprovingItLetsTheCallThroughAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var key = conversationId.ToString(CultureInfo.InvariantCulture);

            var gate = new ToolApprovalGate(ToolApprovalLedger.Shared, key, userName, tenantId);
            gate.Review("CaseNoteInsert", new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" })
                .Should().Be(Jube.AskJooby.Security.Models.ToolApprovalVerdict.Pending);

            var service = await CreateAsync(dbContext, userName);

            var listed = await service.ListApprovalsAsync(conversationId, CancellationToken.None);

            var waiting = listed.Should().ContainSingle().Subject;
            waiting.ToolName.Should().Be("CaseNoteInsert");
            waiting.ArgumentsJson.Should().Be(ToolApprovalLedger.Canonicalise(
                new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" }));
            waiting.Summary.Should().NotBeNullOrWhiteSpace();

            await service.DecideApprovalAsync(conversationId, waiting.Id, true, CancellationToken.None);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();
            ToolApprovalLedger.Shared.ApprovedArguments(waiting.Id, key, userName, tenantId)
                .Should().Be(waiting.ArgumentsJson);
            ToolApprovalLedger.Shared.ApprovedArguments(waiting.Id, key, "somebody-else", tenantId)
                .Should().BeNull();
            gate.Review("CaseNoteInsert", new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" })
                .Should().Be(Jube.AskJooby.Security.Models.ToolApprovalVerdict.Proceed);
        }

        [Fact]
        public async Task AnotherUsersPendingApprovalIsNeverListedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var key = conversationId.ToString(CultureInfo.InvariantCulture);

            new ToolApprovalGate(ToolApprovalLedger.Shared, key, "somebody-else", tenantId)
                .Review("CaseNoteInsert", new Dictionary<string, object?> { ["caseId"] = 1 });

            var service = await CreateAsync(dbContext, userName);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();
        }

        [Fact]
        public async Task
            AfterARestartTheChangeStillWaitingIsListedFromTheRecordedCallAndApprovingItLetsTheRepeatedCallThroughAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var key = conversationId.ToString(CultureInfo.InvariantCulture);
            var runId = await SeedRunAsync(dbContext, conversationId, tenantId, userName);
            await SeedCallAsync(dbContext, runId, "CaseNoteInsert", "{\"note\":\"checked\",\"caseId\":2274}",
                ToolApprovalMessages.Awaiting, DateTime.UtcNow.AddMinutes(-5));

            var service = await CreateAsync(dbContext, userName);

            var listed = (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should()
                .ContainSingle().Subject;
            listed.ToolName.Should().Be("CaseNoteInsert");
            listed.ArgumentsJson.Should().Be(ToolApprovalLedger.Canonicalise(
                new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" }));

            await service.DecideApprovalAsync(conversationId, listed.Id, true, CancellationToken.None);

            new ToolApprovalGate(ToolApprovalLedger.Shared, key, userName, tenantId)
                .Review("CaseNoteInsert", new Dictionary<string, object?> { ["caseId"] = 2274, ["note"] = "checked" })
                .Should().Be(Jube.AskJooby.Security.Models.ToolApprovalVerdict.Proceed);
        }

        [Fact]
        public async Task ADecisionOnARestoredApprovalIsRememberedSoReopeningAgainNeverOffersItAgainAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var runId = await SeedRunAsync(dbContext, conversationId, tenantId, userName);
            await SeedCallAsync(dbContext, runId, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting,
                DateTime.UtcNow.AddMinutes(-1));

            var service = await CreateAsync(dbContext, userName);
            var listed = (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Single();

            await service.DecideApprovalAsync(conversationId, listed.Id, false, CancellationToken.None);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();
        }

        [Fact]
        public async Task AChangeThatJoobyHasRepeatedSinceIsNoLongerWaitingAndApprovingItIsRefusedCleanlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var runId = await SeedRunAsync(dbContext, conversationId, tenantId, userName);
            await SeedCallAsync(dbContext, runId, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting,
                DateTime.UtcNow.AddMinutes(-4));
            await SeedCallAsync(dbContext, runId, "CaseNoteInsert", "{\"caseId\":1}", "Inserted.",
                DateTime.UtcNow.AddMinutes(-2));

            var service = await CreateAsync(dbContext, userName);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();

            var gone = ToolApprovalLedger.IdFor(conversationId.ToString(CultureInfo.InvariantCulture), userName,
                tenantId, ToolApprovalLedger.Hash("CaseNoteInsert",
                    ToolApprovalLedger.Canonicalise(new Dictionary<string, object?> { ["caseId"] = 1 })));

            await FluentActions.Awaiting(() => service.DecideApprovalAsync(conversationId, gone, true,
                    CancellationToken.None))
                .Should().ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.NotFoundException>();

            await FluentActions.Awaiting(() => service.DecideApprovalAsync(conversationId, Guid.NewGuid().ToString("N"),
                    true, CancellationToken.None))
                .Should().ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.NotFoundException>();
        }

        [Fact]
        public async Task ARecordedChangeOlderThanTheLifetimeOfAnApprovalIsNotOfferedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var runId = await SeedRunAsync(dbContext, conversationId, tenantId, userName);
            await SeedCallAsync(dbContext, runId, "CaseNoteInsert", "{\"caseId\":1}", ToolApprovalMessages.Awaiting,
                DateTime.UtcNow - ToolApprovalLedger.Shared.Lifetime - TimeSpan.FromMinutes(1));

            var service = await CreateAsync(dbContext, userName);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();
        }

        [Fact]
        public async Task ARecordedChangeOfAnotherUserOrAnotherTenantIsNeverOfferedOrApprovableAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var (otherTenantId, otherUser) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var otherTenantConversation = await SeedConversationAsync(dbContext, otherTenantId, otherUser);

            var byAnotherUser = await SeedRunAsync(dbContext, conversationId, tenantId, otherUser);
            await SeedCallAsync(dbContext, byAnotherUser, "CaseNoteInsert", "{\"caseId\":7}",
                ToolApprovalMessages.Awaiting, DateTime.UtcNow.AddMinutes(-1));
            var inAnotherTenant = await SeedRunAsync(dbContext, otherTenantConversation, otherTenantId, otherUser);
            await SeedCallAsync(dbContext, inAnotherTenant, "CaseNoteInsert", "{\"caseId\":8}",
                ToolApprovalMessages.Awaiting, DateTime.UtcNow.AddMinutes(-1));

            var service = await CreateAsync(dbContext, userName);

            (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should().BeEmpty();

            var theirs = ToolApprovalLedger.IdFor(conversationId.ToString(CultureInfo.InvariantCulture), userName,
                tenantId, ToolApprovalLedger.Hash("CaseNoteInsert",
                    ToolApprovalLedger.Canonicalise(new Dictionary<string, object?> { ["caseId"] = 7 })));

            await FluentActions.Awaiting(() => service.DecideApprovalAsync(conversationId, theirs, true,
                    CancellationToken.None))
                .Should().ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.NotFoundException>();

            await FluentActions.Awaiting(() => service.ListApprovalsAsync(otherTenantConversation,
                    CancellationToken.None))
                .Should().ThrowAsync<Jube.Service.Exceptions.AskJoobyConversation.NotFoundException>();
        }

        [Fact]
        public async Task ARememberedNoteWaitingForApprovalIsRestoredWithTheDefaultsTheToolAppliesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            var conversationId = await SeedConversationAsync(dbContext, tenantId, userName);
            var key = conversationId.ToString(CultureInfo.InvariantCulture);
            var runId = await SeedRunAsync(dbContext, conversationId, tenantId, userName);
            await SeedCallAsync(dbContext, runId, MemoryTool.RememberToolName,
                "{\"content\":\"Prefers short answers\"}",
                ToolApprovalMessages.RememberAwaitingPrefix +
                " a note that follows this user into later conversations is recalled.",
                DateTime.UtcNow.AddMinutes(-1));

            var service = await CreateAsync(dbContext, userName);
            var listed = (await service.ListApprovalsAsync(conversationId, CancellationToken.None)).Should()
                .ContainSingle().Subject;

            await service.DecideApprovalAsync(conversationId, listed.Id, true, CancellationToken.None);

            new ToolApprovalGate(ToolApprovalLedger.Shared, key, userName, tenantId)
                .Review(MemoryTool.RememberToolName,
                    MemoryTool.ReviewArguments("Prefers short answers", "User", "Fact"))
                .Should().Be(Jube.AskJooby.Security.Models.ToolApprovalVerdict.Proceed);
        }

        private async Task<int> SeedRunAsync(DbContext dbContext, int conversationId, int tenantId,
            string createdUser)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyRun
            {
                AskJoobyConversationId = conversationId, TenantRegistryId = tenantId, AgentType = "general",
                Depth = 0, StatusId = 1, CreatedDate = DateTime.UtcNow, CreatedUser = createdUser
            });
            createdRunIds.Add(id);

            return id;
        }

        private static Task<int> SeedCallAsync(DbContext dbContext, int runId, string tool, string arguments,
            string result, DateTime created)
        {
            return dbContext.InsertAsync(new AskJoobyToolCall
            {
                AskJoobyRunId = runId, ToolName = tool, Arguments = arguments, Result = result, StatusId = 1,
                DurationMs = 5, CreatedDate = created
            });
        }

        private static Task<AskJoobyConversationService> CreateAsync(DbContext dbContext, string userName)
        {
            return AskJoobyConversationService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), new NeverCalledFakeChatClient(), null);
        }

        private async Task<(int TenantId, string UserName)> SeedPermittedUserAsync(DbContext dbContext)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}AskJoobyApprovalTenant{suffix}", Active = 1, Locked = 0,
                Deleted = 0, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdTenantIds.Add(tenantId);

            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}AskJoobyApprovalRole{suffix}", Active = 1,
                Locked = 0, Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleIds.Add(roleId);

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = AskJoobyPermissions.Access, RoleRegistryId = roleId,
                Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}AskJoobyApprovalUser{suffix}";
            createdUsers.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return (tenantId, userName);
        }

        private async Task<int> SeedConversationAsync(DbContext dbContext, int tenantRegistryId, string createdUser)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyConversation
            {
                TenantRegistryId = tenantRegistryId, Guid = Guid.NewGuid(), Title = null,
                CreatedDate = DateTime.UtcNow, CreatedUser = createdUser, Version = 1
            });
            createdConversationIds.Add(id);

            return id;
        }
    }
}