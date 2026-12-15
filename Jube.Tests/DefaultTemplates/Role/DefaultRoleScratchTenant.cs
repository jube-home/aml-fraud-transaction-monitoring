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
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Test.DefaultTemplates.Role
{
    internal sealed class DefaultRoleScratchTenant
    {
        private DefaultRoleScratchTenant(DatabaseFixture fx, int tenantId)
        {
            Fx = fx;
            TenantId = tenantId;
        }

        public DatabaseFixture Fx { get; }

        public int TenantId { get; }

        public static async Task<DefaultRoleScratchTenant> CreateAsync(DatabaseFixture fx)
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}DR{Guid.NewGuid():N}", Active = 1, Locked = 0,
                Deleted = 0, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            return new DefaultRoleScratchTenant(fx, tenantId);
        }

        public async Task<JsonElement> CallAsync(string sql, string function, string names = "{}", int generation = 0,
            int? tenant = null)
        {
            await using var connection = new NpgsqlConnection(Fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using (var create = new NpgsqlCommand(sql, connection))
            {
                await create.ExecuteNonQueryAsync();
            }

            await using var command = new NpgsqlCommand(function, connection);
            command.Parameters.AddWithValue("tenant", tenant ?? TenantId);
            command.Parameters.AddWithValue("user", DatabaseFixture.Prefix);
            command.Parameters.AddWithValue("names", names);
            command.Parameters.AddWithValue("generation", generation);

            return JsonDocument.Parse((string)(await command.ExecuteScalarAsync())!).RootElement.Clone();
        }

        public Task<JsonElement> ProvisionAsync(int generation = 0)
        {
            return CallAsync(DefaultProvisionSql.Role,
                "SELECT pg_temp.default_role_provision(@tenant, @user, @names::jsonb, @generation)::text",
                generation: generation);
        }

        public Task<JsonElement> ResetAsync(int generation = 1)
        {
            return CallAsync(DefaultProvisionSql.Role,
                "SELECT pg_temp.default_role_reset(@tenant, @user, @names::jsonb, @generation)::text",
                generation: generation);
        }

        public Task<JsonElement> PreviewAsync()
        {
            return CallAsync(DefaultProvisionSql.Role, "SELECT pg_temp.default_role_preview(@tenant)::text");
        }

        public async Task<List<RoleRegistry>> RolesAsync(int? tenant = null)
        {
            await using var dbContext = Fx.GetDbContext();
            var id = tenant ?? TenantId;

            return await dbContext.RoleRegistry
                .Where(w => w.TenantRegistryId == id && (w.Deleted == null || w.Deleted == 0))
                .OrderBy(o => o.Id).ToListAsync();
        }

        public async Task<RoleRegistry> RoleAsync(string name)
        {
            return (await RolesAsync()).Find(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))!;
        }

        public async Task<List<int>> PermissionsAsync(int roleId)
        {
            await using var dbContext = Fx.GetDbContext();

            return
            [
                .. (await dbContext.RoleRegistryPermission
                    .Where(w => w.RoleRegistryId == roleId && (w.Deleted == null || w.Deleted == 0))
                    .Select(s => s.PermissionSpecificationId).OrderBy(o => o).ToListAsync())
                .Select(s => s!.Value)
            ];
        }

        public async Task<RoleRegistry> InsertRoleAsync(string name, int locked = 0, params int[] permissions)
        {
            await using var dbContext = Fx.GetDbContext();

            var guid = Guid.NewGuid();
            var id = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = guid, Name = name, Active = 1, Locked = (byte)locked, Deleted = 0, TenantRegistryId = TenantId,
                Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            foreach (var permission in permissions)
            {
                await AddPermissionAsync(dbContext, id, permission);
            }

            return await dbContext.RoleRegistry.FirstAsync(f => f.Id == id);
        }

        public async Task AddPermissionAsync(int roleId, int permission)
        {
            await using var dbContext = Fx.GetDbContext();
            await AddPermissionAsync(dbContext, roleId, permission);
        }

        public async Task RemovePermissionAsync(int roleId, int permission)
        {
            await using var dbContext = Fx.GetDbContext();

            await dbContext.RoleRegistryPermission
                .Where(w => w.RoleRegistryId == roleId && w.PermissionSpecificationId == permission)
                .Set(s => s.Deleted, (byte?)1).UpdateAsync();
        }

        private static Task AddPermissionAsync(DbContext dbContext, int roleId, int permission)
        {
            return dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId, Active = 1,
                Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }
    }
}