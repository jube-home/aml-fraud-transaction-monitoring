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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.AskJooby.RunMonitor
{
    public sealed class RunMonitorSeed(DatabaseFixture fx) : IAsyncDisposable
    {
        private readonly List<int> conversationIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> runIds = [];
        private readonly List<int> routingIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public async ValueTask DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyAgentGuardRejection
                .Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
            await dbContext.AskJoobyTurnEvent.Where(w => runIds.Contains(w.AskJoobyRunId)).DeleteAsync();
            await dbContext.AskJoobyTurnCommand.Where(w => conversationIds.Contains(w.AskJoobyConversationId))
                .DeleteAsync();
            await dbContext.AskJoobyTurnCost.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
            await dbContext.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
            await dbContext.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
            await dbContext.AskJoobyRun.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value)).DeleteAsync();
            await dbContext.AskJoobyRouting.Where(w => routingIds.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyConversation.Where(w => conversationIds.Contains(w.Id)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        public async Task<int> TenantAsync(bool landlord = false)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Mon{Guid.NewGuid():N}"[..40], Active = 1, Locked = 0, Deleted = 0,
                Landlord = (byte)(landlord ? 1 : 0), Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(id);

            return id;
        }

        public async Task<string> UserAsync(int tenant, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}MonRole{suffix}", Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenant, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            roleIds.Add(roleId);

            foreach (var permission in permissions)
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}MonUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenant });

            return userName;
        }

        public async Task<int> ConversationAsync(int tenant, string user)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyConversation
            {
                TenantRegistryId = tenant, Guid = Guid.NewGuid(), Title = null, CreatedDate = DateTime.UtcNow,
                CreatedUser = user, Version = 1
            });

            conversationIds.Add(id);

            return id;
        }

        public async Task<int> RoutingAsync(int tenant, int? conversation, int stage, string agent)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyRouting
            {
                AskJoobyConversationId = conversation, TenantRegistryId = tenant, Stage = stage, AgentType = agent,
                CreatedDate = DateTime.UtcNow
            });

            routingIds.Add(id);

            return id;
        }

        public async Task<int> RunAsync(int tenant, string user, string agent, string task, AskJoobyRunStatus status,
            DateTime created, int? parent = null, int depth = 0, byte? stop = null, long? durationMs = 1000,
            string? result = "the answer", int? conversation = null, int? routing = null, string? stamp = null, DateTime? lastActivity = null)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyRun
            {
                AskJoobyConversationId = conversation, ParentAskJoobyRunId = parent, TenantRegistryId = tenant,
                AgentType = agent, Depth = depth, Task = task, Result = result, StatusId = (byte)status,
                DurationMs = durationMs, CreatedDate = created, CreatedUser = user, StopReasonId = stop,
                AskJoobyRoutingId = routing, SettingsStamp = stamp, LastActivityDate = lastActivity
            });

            runIds.Add(id);

            return id;
        }

        public async Task<int> ToolCallAsync(int run, string tool, string? arguments, string? result,
            DateTime created, AskJoobyToolCallStatus status = AskJoobyToolCallStatus.Completed, long duration = 10)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.InsertWithInt32IdentityAsync(new AskJoobyToolCall
            {
                AskJoobyRunId = run, ToolName = tool, Arguments = arguments, Result = result,
                StatusId = (byte)status, DurationMs = duration, CreatedDate = created
            });
        }

        public async Task ModelCallAsync(int run, int input, int output, int cached, DateTime created,
            AskJoobyFinishReason finish = AskJoobyFinishReason.Stop)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobyModelCall
            {
                AskJoobyRunId = run, ModelTypeId = 1, InputTokens = input, OutputTokens = output,
                CachedInputTokens = cached, FinishReasonId = (byte)finish, DurationMs = 100, FirstChunkMs = 20,
                CreatedDate = created
            });
        }

        public async Task CostAsync(int run, double total)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobyTurnCost
            {
                AskJoobyRunId = run, TotalCost = total, ChatCost = total, CreatedDate = DateTime.UtcNow
            });
        }

        public async Task EventAsync(int tenant, int run, AskJoobyTurnEventKind kind, string? detail, string user,
            DateTime created)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobyTurnEvent
            {
                TenantRegistryId = tenant, AskJoobyRunId = run, KindId = (short)kind, DetailJson = detail,
                CreatedDate = created, CreatedUser = user, Deleted = 0
            });
        }

        public async Task GuardAsync(int tenant, int conversation, string rule, DateTime created)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobyAgentGuardRejection
            {
                AskJoobyConversationId = conversation, TenantRegistryId = tenant, RuleName = rule,
                PipelineName = "scripted", Reason = "scripted", CreatedDate = created, CreatedUser = "scripted"
            });
        }
    }
}
