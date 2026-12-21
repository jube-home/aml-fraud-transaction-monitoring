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
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Security;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.AskJoobyConversation;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Repository.AskJoobySetting;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed class TurnScenario(DatabaseFixture fx) : IAsyncDisposable
    {
        public const string DefaultAsk = "How many EntityAnalysisModel rows are there?";

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ?? throw new InvalidOperationException(
                "Set JubeTestConnectionString (or ConnectionString) to run database-backed tests.");

        private readonly List<int> conversationIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public void Track(int conversationId)
        {
            conversationIds.Add(conversationId);
        }

        public async ValueTask DisposeAsync()
        {
            for (var attempt = 1;; attempt++)
            {
                try
                {
                    await CleanAsync();

                    return;
                }
                catch (Npgsql.PostgresException e) when (e.SqlState == Npgsql.PostgresErrorCodes.ForeignKeyViolation
                                                         && attempt < 10)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt));
                }
            }
        }

        private async Task CleanAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (conversationIds.Count > 0)
            {
                var runIds = await dbContext.AskJoobyRun
                    .Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .Select(w => w.Id).ToListAsync();

                await dbContext.AskJoobyTurnEvent.Where(w => runIds.Contains(w.AskJoobyRunId)).DeleteAsync();
                await dbContext.AskJoobyTurnCommand.Where(w => conversationIds.Contains(w.AskJoobyConversationId))
                    .DeleteAsync();
                await dbContext.AskJoobyTurnCost.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
                await dbContext.AskJoobyRun.Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobyRouting.Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobyCompaction
                    .Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.AskJoobyFile.Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobyMessage.Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobyDataCache
                    .Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.DynamicSqlQueryLog
                    .Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value)).DeleteAsync();
                await dbContext.AskJoobyConversation.Where(w => conversationIds.Contains(w.Id)).DeleteAsync();
            }

            if (tenantIds.Count > 0)
            {
                await dbContext.AskJoobySettingVersion.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value))
                    .DeleteAsync();
                await dbContext.AskJoobySetting.Where(w => tenantIds.Contains(w.TenantRegistryId!.Value))
                    .DeleteAsync();
            }

            if (users.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            }

            if (roleIds.Count > 0)
            {
                await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value))
                    .DeleteAsync();
                await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            }

            if (tenantIds.Count > 0)
            {
                await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        public async Task<string> SeedUserAsync(int tenantId, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..8];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}ScenarioExtraRole{suffix}", Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            roleIds.Add(roleId);

            foreach (var permission in permissions)
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId,
                    Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}ScenarioExtraUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return userName;
        }

        public async Task<int> SeedConversationAsync(int tenantRegistryId, string createdUser)
        {
            await using var dbContext = fx.GetDbContext();

            return await SeedConversationAsync(dbContext, tenantRegistryId, createdUser);
        }

        public async Task<(int TenantId, string UserName)> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await SeedPermittedUserAsync(dbContext);
        }

        public async Task WriteOverrideAsync(int? tenantId, string key, string value)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new AskJoobySetting
            {
                TenantRegistryId = tenantId, Key = key, Value = value, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix, Deleted = 0
            });
        }

        public async Task<TurnScenarioResult> RunAsync(IChatClient client,
            IReadOnlyDictionary<string, string> environment, string ask = DefaultAsk, int? tenantId = null,
            string? userName = null, IAskJoobySettings? resolver = null,
            IEmbeddingGenerator<string, Embedding<float>>? embedder = null, int? existingConversationId = null,
            ExemplarEmbeddingCache? exemplarCache = null, bool withGuidanceExchange = true,
            bool enableValidation = false, int? resumeFromRunId = null, string? pinnedAgentType = null)
        {
            await using var dbContext = fx.GetDbContext();

            if (tenantId is null || userName is null)
            {
                (tenantId, userName) = await SeedPermittedUserAsync(dbContext);
            }

            var conversationId = existingConversationId
                                 ?? await SeedConversationAsync(dbContext, tenantId.Value, userName);

            var dynamicEnvironment = TestDynamicEnvironment.Create(environment);

            var settings = resolver is null
                ? null
                : await resolver.SnapshotAsync(tenantId.Value);

            var service = await AskJoobyConversationService.CreateAsync(dbContext, userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), client, embedder,
                enableValidation: enableValidation, connectionString: connectionString,
                dynamicEnvironment: dynamicEnvironment,
                guidanceExchange: withGuidanceExchange ? new AgentGuidanceExchange() : null, settings: settings);

            service.ExemplarCache = exemplarCache ?? new ExemplarEmbeddingCache();

            var kinds = new List<string>();
            var steps = new List<string>();
            var text = new List<string>();
            var planDetails = new List<string>();
            var health = new List<AskJoobyTurnHealthDto>();

            int? resumeOffered = null;

            await foreach (var item in service.SendMessageAsync(conversationId, ask, null, null, resumeFromRunId,
                               pinnedAgentType, token: CancellationToken.None))
            {
                kinds.Add(item.Kind);

                switch (item)
                {
                    case { Kind: "Resume" }:
                        resumeOffered = item.ResumeFromRunId;
                        break;
                    case { Kind: "Health", Health: not null }:
                        health.Add(item.Health);
                        break;
                    case { Kind: "Step" }:
                        steps.Add(item.Text);
                        break;
                    case { Kind: "Text" } when !string.IsNullOrEmpty(item.Text):
                        text.Add(item.Text);
                        break;
                    case { Kind: "Plan", Detail: not null }:
                        planDetails.Add(item.Detail);
                        break;
                }
            }

            var replayed = await service.GetMessagesAsync(conversationId);

            var rootRun = await dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == conversationId && w.ParentAskJoobyRunId == null)
                .FirstOrDefaultAsync();

            var latestRoot = await dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == conversationId && w.ParentAskJoobyRunId == null)
                .OrderByDescending(o => o.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync();

            var saved = string.Join("\n", replayed
                .Where(entry => entry.Kind == "Text" && !string.IsNullOrEmpty(entry.Text))
                .Select(entry => entry.Text));

            return new TurnScenarioResult(kinds, steps, string.Join("\n", text) + "\n" + saved,
                rootRun?.StopReasonId, rootRun?.SettingsStamp, rootRun?.Id,
                [.. replayed.Select(entry => $"{entry.Kind}|{entry.Text}|{entry.Detail}")], planDetails,
                conversationId, resumeOffered, latestRoot, health);
        }

        public async Task<string> FlagAsync(string userName, int conversationId, int messageId)
        {
            await using var dbContext = fx.GetDbContext();

            var service = await AskJoobyConversationService.CreateAsync(dbContext, userName, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), ScriptedModelClient.FromSteps(), null,
                connectionString: connectionString,
                dynamicEnvironment: TestDynamicEnvironment.Create(new Dictionary<string, string>()));

            return await service.FlagAnswerAsync(conversationId, messageId);
        }

        public static IAskJoobySettings Resolver(IReadOnlyDictionary<string, string>? environment = null)
        {
            var dynamicEnvironment = TestDynamicEnvironment.Create(environment);

            return new AskJoobySettings(new AskJoobySettingOverrideStore(connectionString, TestLog.NoOp),
                new AskJoobySettingEnvironment(dynamicEnvironment), TimeProvider.System);
        }

        private async Task<(int TenantId, string UserName)> SeedPermittedUserAsync(DbContext dbContext)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ScenarioTenant{suffix}", Active = 1, Locked = 0,
                Deleted = 0, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            tenantIds.Add(tenantId);

            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}ScenarioRole{suffix}", Active = 1,
                Locked = 0, Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            roleIds.Add(roleId);

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = AskJoobyPermissions.Access, RoleRegistryId = roleId,
                Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}ScenarioUser{suffix}";
            users.Add(userName);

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
            conversationIds.Add(id);

            return id;
        }
    }
}