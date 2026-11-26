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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GiveTheSeededReviewerItsOwnRoleTests(DatabaseFixture fx)
    {
        private const string ReviewerRoleGuid = """
            (select r."Guid" from "RoleRegistry" r
             join "UserInTenant" t on t."TenantRegistryId" = r."TenantRegistryId" and t."User" = 'Reviewer'
             where r."Name" = 'Process Reviewer' and coalesce(r."Deleted", 0) = 0 order by r."Id" limit 1)
            """;

        private async Task<(string Role, int Version)> ReviewerAsync(Jube.Data.Context.DbContext db)
        {
            var role = await db.ExecuteAsync<string>("""
                select r."Name" from "UserRegistry" u join "RoleRegistry" r on r."Guid" = u."RoleRegistryGuid"
                where u."Name" = 'Reviewer'
                """);

            var version = await db.ExecuteAsync<int>("select \"Version\" from \"UserRegistry\" where \"Name\" = 'Reviewer'");

            return (role, version);
        }

        private static Task SetAsync(Jube.Data.Context.DbContext db, string role, int version)
        {
            return db.ExecuteAsync($"""
                update "UserRegistry" set "RoleRegistryGuid" = {role}, "Version" = {version} where "Name" = 'Reviewer'
                """);
        }

        private const string AdministratorRoleGuid = """
            (select "RoleRegistryGuid" from "UserRegistry" where "Name" = 'Administrator' limit 1)
            """;

        [Fact]
        public async Task AnUneditedReviewerOnTheAdministratorRoleMovesToItsOwnRoleWithTheSamePermissionsAsync()
        {
            await using var db = fx.GetDbContext();

            try
            {
                await SetAsync(db, AdministratorRoleGuid, 1);

                await db.ExecuteAsync(GiveTheSeededReviewerItsOwnRole.Sql);

                (await ReviewerAsync(db)).Role.Should().Be("Process Reviewer");

                (await db.ExecuteAsync<int>("""
                    select count(*)::int from (
                        (select p."PermissionSpecificationId" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                         where r."Name" = 'Process Reviewer' and coalesce(p."Deleted", 0) = 0
                         except
                         select p."PermissionSpecificationId" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                         where r."Name" = 'Administrator' and coalesce(p."Deleted", 0) = 0)
                        union all
                        (select p."PermissionSpecificationId" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                         where r."Name" = 'Administrator' and coalesce(p."Deleted", 0) = 0
                         except
                         select p."PermissionSpecificationId" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                         where r."Name" = 'Process Reviewer' and coalesce(p."Deleted", 0) = 0)) d
                    """)).Should().Be(0, "the new role holds exactly the permissions of Administrator");

                await db.ExecuteAsync(GiveTheSeededReviewerItsOwnRole.Sql);

                (await db.ExecuteAsync<int>("select count(*)::int from \"RoleRegistry\" where \"Name\" = 'Process Reviewer'"))
                    .Should().Be(1, "running again creates nothing further");
            }
            finally
            {
                await SetAsync(db, ReviewerRoleGuid, 1);
            }
        }

        [Fact]
        public async Task APermissionAdministratorGainedAfterTheSeedIsGivenToTheSeededReviewerRoleAsync()
        {
            await using var db = fx.GetDbContext();

            await db.ExecuteAsync("""
                delete from "RoleRegistryPermission" where "Id" = (
                    select p."Id" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                    where r."Name" = 'Process Reviewer' order by p."PermissionSpecificationId" desc limit 1)
                """);

            await db.ExecuteAsync(GiveTheSeededReviewerItsOwnRole.Sql);

            (await db.ExecuteAsync<int>("""
                select count(*)::int from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                where r."Name" = 'Administrator' and coalesce(p."Deleted", 0) = 0 and not exists (
                    select 1 from "RoleRegistryPermission" x join "RoleRegistry" xr on xr."Id" = x."RoleRegistryId"
                    where xr."Name" = 'Process Reviewer' and xr."TenantRegistryId" = r."TenantRegistryId"
                      and x."PermissionSpecificationId" = p."PermissionSpecificationId" and coalesce(x."Deleted", 0) = 0)
                """)).Should().Be(0);
        }

        [Fact]
        public async Task AReviewerAPersonEditedOrAssignedARoleIsNeverRepointedAsync()
        {
            await using var db = fx.GetDbContext();

            try
            {
                await SetAsync(db, AdministratorRoleGuid, 2);
                await db.ExecuteAsync(GiveTheSeededReviewerItsOwnRole.Sql);
                (await ReviewerAsync(db)).Role.Should().Be("Administrator", "an edited user is left as it is");

                await SetAsync(db, "(select \"Guid\" from \"RoleRegistry\" where \"Name\" = 'Process Analyst' order by \"Id\" limit 1)", 1);
                await db.ExecuteAsync(GiveTheSeededReviewerItsOwnRole.Sql);
                (await ReviewerAsync(db)).Role.Should().Be("Process Analyst", "a hand assigned role is never overridden");
            }
            finally
            {
                await SetAsync(db, ReviewerRoleGuid, 1);
            }
        }
    }
}
