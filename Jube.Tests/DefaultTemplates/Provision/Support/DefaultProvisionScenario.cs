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
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Service.Repository.DefaultProvision;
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
using DefaultProvisionPoco = Jube.Data.Poco.DefaultProvision;

namespace Jube.Test.DefaultTemplates.Provision.Support
{
    internal sealed class DefaultProvisionScenario : IAsyncDisposable
    {
        public const int ProvisionPermissionId = 93;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> extraRoleIds = [];

        private DefaultProvisionScenario(DatabaseFixture fx)
        {
            Fx = fx;
            Suffix = Guid.NewGuid().ToString("N")[..8];
            NamePrefix = $"{DatabaseFixture.Prefix}DefaultFx{Suffix}";
        }

        public DatabaseFixture Fx { get; }

        public string Suffix { get; }

        public string NamePrefix { get; }

        public CapturingBus Bus { get; } = new();

        public DefaultProvisionParty A { get; private set; } = null!;

        public DefaultProvisionParty B { get; private set; } = null!;

        public DefaultProvisionFixtureTemplate Alpha { get; private set; } = null!;

        public DefaultProvisionFixtureTemplate Beta { get; private set; } = null!;

        public IReadOnlyList<DefaultProvisionFixtureTemplate> Templates => [Alpha, Beta];

        public int BaselineTemplateCount { get; private set; }

        public int TemplateCount => BaselineTemplateCount + 2;

        public string AlphaTileOneKey => $"{Alpha.Key}.TileOne";

        public string AlphaTileTwoKey => $"{Alpha.Key}.TileTwo";

        public string BetaTileKey => $"{Beta.Key}.Tile";

        public string AlphaFromKey => $"{Alpha.Key}.From";

        public string BetaToKey => $"{Beta.Key}.To";

        public static async Task<DefaultProvisionScenario> CreateAsync(DatabaseFixture fx, bool insertTemplates = true)
        {
            var scenario = new DefaultProvisionScenario(fx);

            await using var dbContext = fx.GetDbContext();

            scenario.A = await PartyAsync(dbContext, fx.Seed.UserWithPermission);
            scenario.B = await PartyAsync(dbContext, fx.Seed.UserTenantB);

            await GrantProvisionAsync(dbContext, scenario.A);
            await GrantProvisionAsync(dbContext, scenario.B);

            scenario.BaselineTemplateCount =
                await dbContext.DefaultVisualisationRegistry.CountAsync(c => c.Deleted == 0);

            if (insertTemplates)
            {
                await scenario.InsertTemplatesAsync(dbContext);
            }

            await scenario.ClearLatchesAsync();

            return scenario;
        }

        public Task<DefaultProvisionService> ServiceAsync(DbContext dbContext, string? user)
        {
            return DefaultProvisionService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, Bus, TestLog.NoOp);
        }

        public Task<DefaultProvisionService> ServiceAsync(DbContext dbContext, string? user,
            IStringLocalizerFactory factory)
        {
            return DefaultProvisionService.CreateAsync(dbContext, user, TestLog.NoOp, factory, Bus, TestLog.NoOp);
        }

        public async Task<DefaultProvisionPoco?> LatchAsync(int tenantId)
        {
            await using var dbContext = Fx.GetDbContext();

            return await dbContext.DefaultProvision.FirstOrDefaultAsync(f => f.TenantRegistryId == tenantId
                                                                             && f.DefaultAreaId == 1
                                                                             && f.Deleted == 0);
        }

        public async Task<List<VisualisationRegistry>> CopiesAsync(int tenantId, bool includeDeleted = false)
        {
            await using var dbContext = Fx.GetDbContext();

            var guids = Templates.Select(s => (Guid?)s.Guid).ToArray();
            var prefix = NamePrefix;

            return await dbContext.VisualisationRegistry
                .Where(w => w.TenantRegistryId == tenantId
                            && (guids.Contains(w.DefaultTemplateGuid) || w.Name.StartsWith(prefix))
                            && (includeDeleted || w.Deleted == null || w.Deleted == 0))
                .OrderBy(o => o.Id)
                .ToListAsync();
        }

        public async Task<VisualisationRegistry> CopyOfAsync(int tenantId, DefaultProvisionFixtureTemplate template)
        {
            await using var dbContext = Fx.GetDbContext();

            return await dbContext.VisualisationRegistry.FirstAsync(f => f.TenantRegistryId == tenantId
                                                                         && f.DefaultTemplateGuid == template.Guid
                                                                         && (f.Deleted == null || f.Deleted == 0));
        }

        public Task<string> ProvisionRawAsync(int tenantId, Guid roleGuid, string user = "tester",
            string names = "{}", int generation = 0)
        {
            return ScalarAsync(
                "SELECT pg_temp.default_visualisation_provision(@tenant, @user, @role, @names::jsonb, @generation)::text",
                ("tenant", tenantId), ("user", user), ("role", roleGuid), ("names", names),
                ("generation", generation));
        }

        public async Task<string> ScalarAsync(string statement, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(Fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using (var create = new NpgsqlCommand(DefaultProvisionSql.Visualisation, connection))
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

        public async Task<int> AddAdministratorRoleAsync(int tenantId)
        {
            await using var dbContext = Fx.GetDbContext();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = Guid.NewGuid(),
                Name = "Administrator",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            extraRoleIds.Add(roleId);

            return roleId;
        }

        public async Task SwitchLandlordAsync(int tenantId)
        {
            await using var dbContext = Fx.GetDbContext();

            await dbContext.UserInTenant.Where(w => w.User == Fx.Seed.LandlordUser)
                .Set(s => s.TenantRegistryId, tenantId).UpdateAsync();
        }

        public async Task<int> LandlordHomeAsync()
        {
            await using var dbContext = Fx.GetDbContext();

            return await dbContext.TenantRegistry
                .Where(w => w.Landlord == 1 && w.Name.StartsWith(DatabaseFixture.Prefix))
                .Select(s => s.Id).FirstAsync();
        }

        public Task ClearLatchesAsync()
        {
            return ExecuteAsync("DELETE FROM \"DefaultProvision\" WHERE \"TenantRegistryId\" = ANY(@tenants)",
                ("tenants", new[] { A.TenantId, B.TenantId }));
        }

        public async ValueTask DisposeAsync()
        {
            await ExecuteAsync("""
                               CREATE TEMP TABLE zz_ids AS
                               SELECT r."Id", r."Guid" FROM "VisualisationRegistry" r
                               WHERE r."Name" LIKE @prefix OR r."DefaultTemplateGuid" = ANY(@guids)
                                  OR (r."TenantRegistryId" = ANY(@tenants) AND r."DefaultTemplateGuid" IS NOT NULL);
                               DELETE FROM "VisualisationRegistryDatasourceExecutionLogParameter" WHERE "VisualisationRegistryDatasourceExecutionLogId" IN
                                   (SELECT l."Id" FROM "VisualisationRegistryDatasourceExecutionLog" l WHERE l."VisualisationRegistryDatasourceId" IN
                                       (SELECT d."Id" FROM "VisualisationRegistryDatasource" d WHERE d."VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids)));
                               DELETE FROM "VisualisationRegistryDatasourceExecutionLog" WHERE "VisualisationRegistryDatasourceId" IN
                                   (SELECT d."Id" FROM "VisualisationRegistryDatasource" d WHERE d."VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids));
                               DELETE FROM "VisualisationRegistryDatasourceSeries" WHERE "VisualisationRegistryDatasourceId" IN
                                   (SELECT d."Id" FROM "VisualisationRegistryDatasource" d WHERE d."VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids));
                               DELETE FROM "VisualisationRegistryDatasourceVersion" WHERE "VisualisationRegistryDatasourceId" IN
                                   (SELECT d."Id" FROM "VisualisationRegistryDatasource" d WHERE d."VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids));
                               DELETE FROM "VisualisationRegistryParameterVersion" WHERE "VisualisationRegistryParameterId" IN
                                   (SELECT p."Id" FROM "VisualisationRegistryParameter" p WHERE p."VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids));
                               DELETE FROM "VisualisationRegistryDatasource" WHERE "VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids);
                               DELETE FROM "VisualisationRegistryParameter" WHERE "VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids);
                               DELETE FROM "VisualisationRegistryRole" WHERE "VisualisationRegistryGuid" IN (SELECT "Guid" FROM zz_ids);
                               DELETE FROM "VisualisationRegistryVersion" WHERE "VisualisationRegistryId" IN (SELECT "Id" FROM zz_ids);
                               DELETE FROM "VisualisationRegistry" WHERE "Id" IN (SELECT "Id" FROM zz_ids);
                               DELETE FROM "VisualisationRegistryRole" g WHERE g."CreatedUser" LIKE 'ZzTest%'
                                   AND NOT EXISTS (SELECT 1 FROM "VisualisationRegistry" r WHERE r."Guid" = g."VisualisationRegistryGuid");
                               DELETE FROM "DefaultProvision" WHERE "TenantRegistryId" = ANY(@tenants);
                               DELETE FROM "DefaultVisualisationRegistryDatasourceSeries" WHERE "DefaultVisualisationRegistryDatasourceId" IN
                                   (SELECT d."Id" FROM "DefaultVisualisationRegistryDatasource" d WHERE d."Key" LIKE @keys);
                               DELETE FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" LIKE @keys;
                               DELETE FROM "DefaultVisualisationRegistryParameter" WHERE "Key" LIKE @keys;
                               DELETE FROM "DefaultVisualisationRegistry" WHERE "Key" LIKE @keys;
                               DELETE FROM "RoleRegistry" WHERE "Id" = ANY(@extraRoles);
                               """,
                ("prefix", NamePrefix + "%"),
                ("guids", Templates.Select(s => s.Guid).ToArray()),
                ("tenants", new[] { A.TenantId, B.TenantId }),
                ("keys", $"ZzTestFx{Suffix}%"),
                ("extraRoles", extraRoleIds.ToArray()));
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

        private static async Task GrantProvisionAsync(DbContext dbContext, DefaultProvisionParty party)
        {
            if (await dbContext.RoleRegistryPermission.AnyAsync(a => a.RoleRegistryId == party.RoleId
                                                                     && a.PermissionSpecificationId ==
                                                                     ProvisionPermissionId))
            {
                return;
            }

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(),
                PermissionSpecificationId = ProvisionPermissionId,
                RoleRegistryId = party.RoleId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private async Task InsertTemplatesAsync(DbContext dbContext)
        {
            var now = DateTime.UtcNow;

            Alpha = await InsertRegistryAsync(dbContext, $"ZzTestFx{Suffix}.Alpha", $"{NamePrefix} Alpha",
                "Alpha description", 12, 120, 100, 1, 1, now);
            Beta = await InsertRegistryAsync(dbContext, $"ZzTestFx{Suffix}.Beta", $"{NamePrefix} Beta", null, 6, 100,
                90,
                2, 2, now);

            await InsertParameterAsync(dbContext, Alpha, AlphaFromKey, "From", "Days back", 4, "30", 0, now);
            await InsertParameterAsync(dbContext, Beta, BetaToKey, "To", null, 4, "0", 1, now);

            var tileOne = await InsertDatasourceAsync(dbContext, Alpha, AlphaTileOneKey, "Tile one", "Shows one",
                "SELECT 1 AS \"Label\", 2 AS \"Amount\", 3 AS \"Extra\"", 10, 1, 4, 3, 1, 1, 2, null, now);
            var tileTwo = await InsertDatasourceAsync(dbContext, Alpha, AlphaTileTwoKey, "Tile two", null,
                "SELECT 5 AS \"Total\"", 20, 0, 2, 2, null, null, 29, "<p>{{ Total }}</p>", now);
            var betaTile = await InsertDatasourceAsync(dbContext, Beta, BetaTileKey, "Tile", null,
                "SELECT 7 AS \"Value\"", 10, 0, 3, 2, null, null, null, null, now);

            await InsertSeriesAsync(dbContext, tileOne, "Label", 1, 1, 1, 1, now);
            await InsertSeriesAsync(dbContext, tileOne, "Amount", 2, 2, 2, 1, now);
            await InsertSeriesAsync(dbContext, tileOne, "Extra", 2, 3, null, null, now);
            await InsertSeriesAsync(dbContext, tileTwo, "Total", 2, 1, null, null, now);
            await InsertSeriesAsync(dbContext, betaTile, "Value", 2, 1, 2, 1, now);
        }

        private static async Task<DefaultProvisionFixtureTemplate> InsertRegistryAsync(DbContext dbContext, string key,
            string name, string? description, int columns, int columnWidth, int rowHeight, int sortOrder,
            int contextKindId, DateTime now)
        {
            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new DefaultVisualisationRegistry
            {
                Guid = guid,
                Key = key,
                Name = name,
                Description = description,
                ContextKindId = (short)contextKindId,
                Columns = columns,
                ColumnWidth = columnWidth,
                RowHeight = rowHeight,
                SortOrder = sortOrder,
                CreatedDate = now,
                CreatedUser = "Administrator"
            });

            return new DefaultProvisionFixtureTemplate(id, guid, key, name, description ?? string.Empty);
        }

        private static Task InsertParameterAsync(DbContext dbContext, DefaultProvisionFixtureTemplate registry,
            string key, string name, string? description, int dataTypeId, string defaultValue, int required,
            DateTime now)
        {
            return dbContext.InsertAsync(new DefaultVisualisationRegistryParameter
            {
                Guid = Guid.NewGuid(),
                DefaultVisualisationRegistryId = registry.Id,
                Key = key,
                Name = name,
                Description = description,
                DataTypeId = (short)dataTypeId,
                DefaultValue = defaultValue,
                Required = (short)required,
                CreatedDate = now,
                CreatedUser = "Administrator"
            });
        }

        private static Task<int> InsertDatasourceAsync(DbContext dbContext,
            DefaultProvisionFixtureTemplate registry, string key, string name, string? description, string command,
            int priority, int includeGrid, int columnSpan, int rowSpan, int? columnStart, int? rowStart,
            int? displayKindId, string? templateText, DateTime now)
        {
            return dbContext.InsertWithInt32IdentityAsync(new DefaultVisualisationRegistryDatasource
            {
                Guid = Guid.NewGuid(),
                DefaultVisualisationRegistryId = registry.Id,
                Key = key,
                Name = name,
                Description = description,
                Command = command,
                Priority = priority,
                IncludeGrid = (short)includeGrid,
                ColumnSpan = columnSpan,
                RowSpan = rowSpan,
                ColumnStart = columnStart,
                RowStart = rowStart,
                DisplayKindId = displayKindId,
                TemplateText = templateText,
                CreatedDate = now,
                CreatedUser = "Administrator"
            });
        }

        private static Task InsertSeriesAsync(DbContext dbContext, int datasourceId, string name, int dataTypeId,
            int ordinal, int? roleId, int? roleOrder, DateTime now)
        {
            return dbContext.InsertAsync(new DefaultVisualisationRegistryDatasourceSeries
            {
                DefaultVisualisationRegistryDatasourceId = datasourceId,
                Name = name,
                DataTypeId = dataTypeId,
                Ordinal = ordinal,
                RoleId = roleId,
                RoleOrder = roleOrder,
                CreatedDate = now,
                CreatedUser = "Administrator"
            });
        }
    }
}