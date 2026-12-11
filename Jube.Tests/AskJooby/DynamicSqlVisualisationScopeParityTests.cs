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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Security;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.Visualisation;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class DynamicSqlVisualisationScopeParityTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<int> registryIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();
            var guids = db.VisualisationRegistry.Where(w => registryIds.Contains(w.Id)).Select(s => s.Guid);

            await db.VisualisationRegistryDatasource.Where(w => registryIds.Contains(w.VisualisationRegistryId ?? 0))
                .DeleteAsync();
            await db.VisualisationRegistryParameter.Where(w => registryIds.Contains(w.VisualisationRegistryId ?? 0))
                .DeleteAsync();
            await db.VisualisationRegistryRole.Where(w => guids.Contains(w.VisualisationRegistryGuid)).DeleteAsync();
            await db.VisualisationRegistry.Where(w => registryIds.Contains(w.Id)).DeleteAsync();
            await db.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await db.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await db.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await db.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        private static string Cap(string value)
        {
            return value.Length <= 40 ? value : value[..40];
        }

        private async Task<int> InsertTenantAsync(DbContext db)
        {
            var id = await db.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = Cap($"{DatabaseFixture.Prefix}VisScope{Guid.NewGuid():N}"), Active = 1, Locked = 0,
                Deleted = 0, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            tenantIds.Add(id);

            return id;
        }

        private async Task<Guid> InsertRoleAsync(DbContext db, int tenantId, byte deleted = 0)
        {
            var guid = Guid.NewGuid();
            roleIds.Add(await db.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = guid, Name = Cap($"{DatabaseFixture.Prefix}VisScopeR{Guid.NewGuid():N}"), Active = 1,
                Locked = 0, Deleted = deleted, TenantRegistryId = tenantId, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            }));

            return guid;
        }

        private async Task<string> InsertUserAsync(DbContext db, Guid roleGuid, int inTenant)
        {
            var user = Cap($"{DatabaseFixture.Prefix}VisScopeU{Guid.NewGuid():N}");
            users.Add(user);

            await db.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = user, Email = $"{user}@example.invalid",
                Password = "not-used-by-permission-checks", Active = 1, PasswordLocked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            await db.InsertAsync(new UserInTenant { User = user, TenantRegistryId = inTenant });

            return user;
        }

        private async Task<VisRegistryRow> InsertRegistryAsync(DbContext db, int tenantId, params (Guid Role, byte Deleted)[] grants)
        {
            var registry = await VisSupport.InsertRegistryAsync(db, tenantId, "VisScope", true, true);
            registryIds.Add(registry.Id);

            await VisSupport.InsertDatasourceAsync(db, registry.Id, "VisScopeDs");
            await VisSupport.InsertParameterAsync(db, registry.Id, "VisScopePa");

            foreach (var (role, deleted) in grants)
            {
                await db.InsertAsync(new VisualisationRegistryRole
                {
                    VisualisationRegistryGuid = registry.Guid, RoleRegistryGuid = role, Guid = Guid.NewGuid(),
                    Deleted = deleted, Version = 1, CreatedUser = DatabaseFixture.Prefix,
                    CreatedDate = DateTime.UtcNow
                });
            }

            return registry;
        }

        private async Task<List<long>> ScopeAsync(DbContext db, string table, string user, string parentColumn)
        {
            var template = DynamicSqlTableAccess.BuildAllowedTables(user, _ => true)[table];
            var arranged = string.Join(",", registryIds);

            return await db.QueryToListAsync<long>(
                $"SELECT q.\"{parentColumn}\"::bigint FROM ({template}) q WHERE q.\"{parentColumn}\" IN ({arranged}) ORDER BY 1",
                CancellationToken.None);
        }

        [Fact]
        public async Task TheAskJoobyScopeAndTheRepositoriesAgreeOnEveryGrantOrphanAndLandlordCaseAsync()
        {
            await using var db = fx.GetDbContext();

            var tenant = await InsertTenantAsync(db);
            var otherTenant = await InsertTenantAsync(db);
            var landlordRoleGuid = await db.UserRegistry.Where(u => u.Name == fx.Seed.LandlordUser)
                .Select(u => u.RoleRegistryGuid).FirstAsync();
            var landlordTenant = (await db.RoleRegistry.Where(r => r.Guid == landlordRoleGuid)
                .Select(r => r.TenantRegistryId).FirstAsync()).Required();

            var grantedRole = await InsertRoleAsync(db, tenant);
            var ordinaryRole = await InsertRoleAsync(db, tenant);
            var deletedRole = await InsertRoleAsync(db, tenant, 1);
            var otherTenantRole = await InsertRoleAsync(db, otherTenant);
            var landlordRole = await InsertRoleAsync(db, landlordTenant);

            var granted = await InsertUserAsync(db, grantedRole, tenant);
            var ordinary = await InsertUserAsync(db, ordinaryRole, tenant);
            var landlord = await InsertUserAsync(db, landlordRole, tenant);

            var held = await InsertRegistryAsync(db, tenant, (grantedRole, 0));
            var none = await InsertRegistryAsync(db, tenant);
            var deletedGrant = await InsertRegistryAsync(db, tenant, (grantedRole, 1));
            var toDeletedRole = await InsertRegistryAsync(db, tenant, (deletedRole, 0));
            var toMissingRole = await InsertRegistryAsync(db, tenant, (Guid.NewGuid(), 0));
            var toOtherTenant = await InsertRegistryAsync(db, tenant, (otherTenantRole, 0));
            var orphans = new[] { none.Id, deletedGrant.Id, toDeletedRole.Id, toMissingRole.Id, toOtherTenant.Id };

            var expected = new Dictionary<string, long[]>
            {
                [granted] = [held.Id],
                [ordinary] = [],
                [landlord] = [.. orphans.Select(s => (long)s).Order()]
            };

            foreach (var (user, ids) in expected)
            {
                var repository = await VisualisationVisibility.Visible(db, user)
                    .Where(w => registryIds.Contains(w.Id)).Select(s => (long)s.Id).OrderBy(o => o).ToListAsync();

                repository.Should().Equal(ids, $"the repositories for {user}");
                (await ScopeAsync(db, "VisualisationRegistry", user, "Id")).Should()
                    .Equal(ids, $"the Ask Jooby scope of the visualisation for {user}");
                (await ScopeAsync(db, "VisualisationRegistryDatasource", user, "VisualisationRegistryId")).Should()
                    .Equal(ids, $"the Ask Jooby scope of the tiles for {user}");
                (await ScopeAsync(db, "VisualisationRegistryParameter", user, "VisualisationRegistryId")).Should()
                    .Equal(ids, $"the Ask Jooby scope of the parameters for {user}");
            }
        }
    }
}
