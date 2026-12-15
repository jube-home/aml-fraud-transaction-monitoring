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
using System.Text.Json;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Service.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Reactivity;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Jube.Test.DefaultTemplates.Process.Support
{
    internal sealed class DefaultProcessScenario : IAsyncDisposable
    {
        public const int ProvisionPermissionId = 94;
        public const short ProcessAreaId = 2;

        private const string ClearSql = """
                                        DELETE FROM "ProcessDefinitionVersion" WHERE "ProcessDefinitionId" IN
                                            (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants) AND "DefaultTemplateGuid" IS NOT NULL);
                                        DELETE FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants) AND "DefaultTemplateGuid" IS NOT NULL;
                                        DELETE FROM "ProcessDefinitionVersion" WHERE "ProcessDefinitionId" IN
                                            (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants) AND "CreatedUser" LIKE 'zz-default-process%');
                                        DELETE FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants) AND "CreatedUser" LIKE 'zz-default-process%';
                                        DELETE FROM "DefaultProvision" WHERE "TenantRegistryId" = ANY(@tenants) AND "DefaultAreaId" = 2;
                                        """;

        private const string WipeSql = """
                                       DELETE FROM "ProcessBinding" WHERE "TenantRegistryId" = ANY(@tenants);
                                       DELETE FROM "ProcessDefinitionVersion" WHERE "ProcessDefinitionId" IN
                                           (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants));
                                       DELETE FROM "ProcessDefinition" WHERE "TenantRegistryId" = ANY(@tenants);
                                       DELETE FROM "DefaultProvision" WHERE "TenantRegistryId" = ANY(@tenants);
                                       """;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdTenants = [];
        private readonly List<string> fixtureKeys = [];
        private readonly List<(int RoleId, int PermissionId)> grantedPermissions = [];

        private DefaultProcessScenario(DatabaseFixture fx)
        {
            Fx = fx;
        }

        public DatabaseFixture Fx { get; }

        public CapturingBus Bus { get; } = new();

        public DefaultProvisionParty A { get; private set; } = null!;

        public DefaultProvisionParty B { get; private set; } = null!;

        public int TemplateCount { get; private set; }

        public static async Task<DefaultProcessScenario> CreateAsync(DatabaseFixture fx)
        {
            var scenario = new DefaultProcessScenario(fx);

            await using var dbContext = fx.GetDbContext();

            scenario.A = await PartyAsync(dbContext, fx.Seed.UserWithPermission);
            scenario.B = await PartyAsync(dbContext, fx.Seed.UserTenantB);
            scenario.TemplateCount = await dbContext.DefaultProcessDefinition.CountAsync(c => c.Deleted == 0);

            await scenario.ExecuteAsync(
                "DELETE FROM \"DefaultProcessDefinition\" WHERE \"Key\" LIKE 'zz-default-process-%'");
            await scenario.ClearAsync();

            return scenario;
        }

        public Task<DefaultProvisionService> ServiceAsync(DbContext dbContext, string? user)
        {
            return DefaultProvisionService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, Bus, TestLog.NoOp);
        }

        public async Task GrantAsync(DefaultProvisionParty party, int permissionId = ProvisionPermissionId)
        {
            await using var dbContext = Fx.GetDbContext();

            if (await dbContext.RoleRegistryPermission.AnyAsync(a => a.RoleRegistryId == party.RoleId
                                                                     && a.PermissionSpecificationId == permissionId))
            {
                return;
            }

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(),
                PermissionSpecificationId = permissionId,
                RoleRegistryId = party.RoleId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            grantedPermissions.Add((party.RoleId, permissionId));
        }

        public async Task<int> NewTenantAsync()
        {
            await using var dbContext = Fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}DefaultProcess{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            createdTenants.Add(id);

            return id;
        }

        public async Task<DefaultProvision?> LatchAsync(int tenantId)
        {
            await using var dbContext = Fx.GetDbContext();

            return await dbContext.DefaultProvision.FirstOrDefaultAsync(f => f.TenantRegistryId == tenantId
                                                                             && f.DefaultAreaId == ProcessAreaId
                                                                             && f.Deleted == 0);
        }

        public Task<JsonElement> ProvisionAsync(int tenantId, string user = "Administrator",
            string names = "{}", int generation = 0)
        {
            return CallAsync("default_process_provision", tenantId, user, names, generation);
        }

        public Task<JsonElement> ResetAsync(int tenantId, string user = "Administrator", string names = "{}",
            int generation = 1)
        {
            return CallAsync("default_process_reset", tenantId, user, names, generation);
        }

        public async Task<JsonElement> PreviewAsync(int tenantId)
        {
            var json = await ScalarAsync("SELECT pg_temp.default_process_preview(@tenant)::text", ("tenant", tenantId));

            return JsonDocument.Parse(json).RootElement.Clone();
        }

        public async Task<List<ProcessDefinition>> DefinitionsAsync(int tenantId, bool includeDeleted = false)
        {
            await using var dbContext = Fx.GetDbContext();

            return await dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantId && (includeDeleted || w.Deleted == 0))
                .OrderBy(o => o.Id)
                .ToListAsync();
        }

        public async Task<List<ProcessDefinitionVersion>> VersionsAsync(int tenantId, string key,
            byte kindId = 1)
        {
            await using var dbContext = Fx.GetDbContext();

            return await (from v in dbContext.ProcessDefinitionVersion
                join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                where d.TenantRegistryId == tenantId && d.DefinitionKey == key && d.KindId == kindId && v.Deleted == 0
                orderby v.VersionNumber
                select v).ToListAsync();
        }

        public async Task<string> ScalarAsync(string statement, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(Fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using (var create = new NpgsqlCommand(DefaultProvisionSql.Process, connection))
            {
                await create.ExecuteNonQueryAsync();
            }

            await using var command = new NpgsqlCommand(statement, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return (string)(await command.ExecuteScalarAsync())!;
        }

        public async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(Fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            await command.ExecuteNonQueryAsync();
        }

        public async Task<T> QueryAsync<T>(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(Fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            var result = await command.ExecuteScalarAsync();

            return result is null or DBNull
                ? default!
                : (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T),
                    CultureInfo.InvariantCulture);
        }

        public async Task<DefaultProcessTemplateRow> InsertFixtureTemplateAsync(string suffix)
        {
            var source = DefaultProcessTemplateSource.Rows().First(f => f.Key == "escalate-on-breach");
            var key = $"zz-default-process-{suffix}";
            var guid = DefaultProcessTemplateSource.TemplateGuid(1, key);

            await ExecuteAsync("""
                               INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                   "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson", "CalledKeysJson", "DecisionKeysJson",
                                   "RunAsUser", "SortOrder", "CreatedDate", "CreatedUser", "Deleted")
                               VALUES (@guid, @key, 1, @type, @name, @description, @content, @hash, @guard, @ttl, @topics, @called, @decisions,
                                   NULL, 1000, now() at time zone 'utc', 'Administrator', 0)
                               """,
                ("guid", guid), ("key", key), ("type", (object?)source.ProcessTypeId ?? DBNull.Value),
                ("name", $"Fixture {suffix}"), ("description", "A fixture template."), ("content", source.Content),
                ("hash", source.ContentHash), ("guard", source.GuardVersion),
                ("ttl", (object?)source.HistoryTimeToLiveDays ?? DBNull.Value), ("topics", source.TopicsJson),
                ("called", source.CalledKeysJson), ("decisions", source.DecisionKeysJson));

            fixtureKeys.Add(key);

            return source with
            {
                Guid = guid, Key = key, Name = $"Fixture {suffix}", Description = "A fixture template.",
                SortOrder = 1000
            };
        }

        public Task ClearAsync()
        {
            return ExecuteAsync(ClearSql, ("tenants", new[] { A.TenantId, B.TenantId }));
        }

        public async ValueTask DisposeAsync()
        {
            await ClearAsync();

            if (fixtureKeys.Count > 0)
            {
                await ExecuteAsync("DELETE FROM \"DefaultProcessDefinition\" WHERE \"Key\" = ANY(@keys)",
                    ("keys", fixtureKeys.ToArray()));
            }

            if (createdTenants.Count > 0)
            {
                await ExecuteAsync(WipeSql, ("tenants", createdTenants.ToArray()));
                await ExecuteAsync("DELETE FROM \"TenantRegistry\" WHERE \"Id\" = ANY(@tenants)",
                    ("tenants", createdTenants.ToArray()));
            }

            foreach (var (roleId, permissionId) in grantedPermissions)
            {
                await ExecuteAsync(
                    "DELETE FROM \"RoleRegistryPermission\" WHERE \"RoleRegistryId\" = @role AND \"PermissionSpecificationId\" = @permission AND \"CreatedUser\" = @user",
                    ("role", roleId), ("permission", permissionId), ("user", DatabaseFixture.Prefix));
            }
        }

        private async Task<JsonElement> CallAsync(string function, int tenantId, string user, string names,
            int generation)
        {
            var json = await ScalarAsync(
                $"SELECT pg_temp.{function}(@tenant, @user, @names::jsonb, @generation)::text", ("tenant", tenantId),
                ("user", user), ("names", names), ("generation", generation));

            return JsonDocument.Parse(json).RootElement.Clone();
        }

        private static async Task<DefaultProvisionParty> PartyAsync(DbContext dbContext, string user)
        {
            var tenantId = await dbContext.UserInTenant.Where(w => w.User == user).Select(s => s.TenantRegistryId)
                .FirstAsync();
            var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == user).Select(s => s.RoleRegistryGuid)
                .FirstAsync();
            var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == roleGuid).Select(s => s.Id).FirstAsync();

            return new DefaultProvisionParty(user, tenantId, roleId, roleGuid);
        }
    }
}