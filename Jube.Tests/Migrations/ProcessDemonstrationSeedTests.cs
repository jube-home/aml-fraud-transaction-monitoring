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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ProcessDemonstrationSeedTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DbContext? context;

        private DbContext Db => context!;

        public Task InitializeAsync()
        {
            context = fx.GetDbContext();
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }
        }

        private async Task SeedAsync()
        {
            var tenant = await Db.ExecuteAsync<int?>("""
                                                     select m."TenantRegistryId" from "EntityAnalysisModel" m
                                                     where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid and coalesce(m."Deleted", 0) = 0
                                                     """);

            if (tenant is not null)
            {
                await new ProcessLibraryInstaller(Db, new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                        TestLog.NoOp)
                    .InstallTenantAsync(tenant.Value);
            }

            await new ProcessDemonstrationSeeder(Db).SeedAsync();
        }

        [Fact]
        public async Task ReviewerIsSeededOnceInTheTenantOfAdministratorInItsOwnRoleWithAnExpiredPasswordAsync()
        {
            (await Db.ExecuteAsync<int>(
                    "select count(*)::int from \"UserRegistry\" where \"Name\" = 'Reviewer' and coalesce(\"Deleted\", 0) = 0"))
                .Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "UserRegistry" r join "UserRegistry" a on a."Name" = 'Administrator'
                                        join "RoleRegistry" rr on rr."Guid" = r."RoleRegistryGuid" and rr."Name" = 'Process Reviewer'
                                        join "RoleRegistry" ar on ar."Guid" = a."RoleRegistryGuid" and ar."TenantRegistryId" = rr."TenantRegistryId"
                                        where r."Name" = 'Reviewer' and r."RoleRegistryGuid" <> a."RoleRegistryGuid" and r."Active" = 1
                                          and r."CreatedUser" = 'Administrator' and r."PasswordExpiryDate" <= now() at time zone 'utc'
                                        """)).Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "UserInTenant" r join "UserInTenant" a on a."User" = 'Administrator' and a."TenantRegistryId" = r."TenantRegistryId"
                                        where r."User" = 'Reviewer'
                                        """)).Should().Be(1);

            var hash = await Db.ExecuteAsync<string>(
                "select \"Password\" from \"UserRegistry\" where \"Name\" = 'Reviewer'");

            hash.Should().StartWith("$argon2");
        }

        [Fact]
        public async Task SupervisorAndAnalystAreSeededInTheirOwnRolesWithTheDocumentedPermissionsAsync()
        {
            foreach (var (user, role) in new[] { ("Supervisor", "Process Supervisor"), ("Analyst", "Process Analyst") })
            {
                (await Db.ExecuteAsync<int>("""
                                            select count(*)::int from "UserRegistry" u join "RoleRegistry" r on r."Guid" = u."RoleRegistryGuid"
                                            where u."Name" = @user and r."Name" = @role and u."Active" = 1 and u."CreatedUser" = 'Administrator'
                                              and u."PasswordExpiryDate" <= now() at time zone 'utc' and u."Password" like '$argon2%'
                                            """, new DataParameter("user", user), new DataParameter("role", role)))
                    .Should().Be(1, user);

                (await Db.ExecuteAsync<int>("""
                                            select count(*)::int from "UserInTenant" t join "UserInTenant" a on a."User" = 'Administrator' and a."TenantRegistryId" = t."TenantRegistryId"
                                            where t."User" = @user
                                            """, new DataParameter("user", user))).Should().Be(1, user);
            }

            var supervisor = await PermissionsAsync("Process Supervisor");

            supervisor.Should().Contain([1, 82, 83, 84]);
            supervisor.Should().NotContain([81, 85, 86]);
            (await PermissionsAsync("Process Analyst")).Should().Equal(1, 37, 68, 77, 83);
            (await PermissionsAsync("Process Reviewer")).Distinct().Should().Equal(
                (await PermissionsAsync("Administrator")).Distinct().Except([27, 41, 42, 43, 93, 94, 95, 96, 97]),
                "Reviewer holds the live permissions of Administrator but the retired ones and the provisioning ones, in a role of its own");

            return;

            async Task<List<int>> PermissionsAsync(string role)
            {
                return
                [
                    .. await Db.QueryToListAsync<int>("""
                                                      select p."PermissionSpecificationId" from "RoleRegistryPermission" p join "RoleRegistry" r on r."Id" = p."RoleRegistryId"
                                                      join "TenantRegistry" t on t."Id" = r."TenantRegistryId"
                                                      where r."Name" = @role and t."Name" not like 'ZzTest%' and coalesce(p."Deleted", 0) = 0 order by 1
                                                      """, new DataParameter("role", role))
                ];
            }
        }

        [Fact]
        public async Task OffersAreSeededForTheDemonstrationStatusesAndWorkflowAndSeedingAgainAddsNothingAsync()
        {
            await SeedAsync();

            const string count = """
                                 select count(*)::int from "ProcessOffer" o
                                 join "CaseWorkflowStatus" s on s."Guid" = o."EntityGuid" and o."EntityKindId" = 3
                                 where s."Name" = @name
                                 """;

            var restricted = await Db.ExecuteAsync<int>(count, new DataParameter("name", "Restricted"));

            restricted.Should().BeGreaterThan(0,
                "the demonstration seeder offers the review statuses on every database; nothing was found, so the seed was not applied");

            restricted.Should().Be(3);
            (await Db.ExecuteAsync<int>(count, new DataParameter("name", "First Line Review"))).Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "ProcessOffer" o join "CaseWorkflow" w on w."Guid" = o."EntityGuid" and o."EntityKindId" = 4
                                        where w."Name" = 'Detailed Account Financial Transactions Cases' and o."DefinitionKey" = 'request-information'
                                        """)).Should().Be(1);

            var before = await Db.ExecuteAsync<int>("select count(*)::int from \"ProcessOffer\"");

            await SeedAsync();

            (await Db.ExecuteAsync<int>("select count(*)::int from \"ProcessOffer\"")).Should().Be(before);
        }

        [Fact]
        public void TheStartFormOfThePlatformHealthReviewIsATemplateThatCollectsOnlyTo()
        {
            Jube.Service.Charts.Datasource.Template.DatasourceTemplate
                .CompileForm(ProcessLibrary.PlatformHealthStartFormHtml).Fields
                .Select(f => f.Name).Should().Equal("to");
        }

        [Fact]
        public async Task TheStartFormIsSeededOnceInTheDemonstrationWorkflowWithRolesAndOffersAsync()
        {
            await SeedAsync();

            var forms = await Db.ExecuteAsync<int>(
                "select count(*)::int from \"CaseWorkflowForm\" where \"Guid\" = @guid::uuid",
                new DataParameter("guid", ProcessLibrary.PlatformHealthStartFormGuid));

            forms.Should().BeGreaterThan(0,
                "the demonstration seeder seeds the start form on every database; nothing was found, so the seed was not applied");

            forms.Should().Be(1);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "CaseWorkflowForm" f join "CaseWorkflow" w on w."Id" = f."CaseWorkflowId"
                                        where f."Guid" = @guid::uuid and f."Active" = 1 and coalesce(f."Deleted", 0) = 0
                                          and w."Name" = 'Detailed Account Financial Transactions Cases'
                                        """, new DataParameter("guid", ProcessLibrary.PlatformHealthStartFormGuid)))
                .Should().Be(1);

            (await Db.ExecuteAsync<int>(
                "select count(*)::int from \"CaseWorkflowFormRole\" where \"CaseWorkflowFormGuid\" = @guid::uuid",
                new DataParameter("guid", ProcessLibrary.PlatformHealthStartFormGuid))).Should().BeGreaterThan(0);

            const string offers = """
                                  select count(*)::int from "ProcessOffer" where "DefinitionKey" = 'platform-health-review'
                                  """;

            var before = await Db.ExecuteAsync<int>(offers);

            before.Should().BeGreaterThan(0);

            await SeedAsync();

            (await Db.ExecuteAsync<int>(offers)).Should().Be(before);
            (await Db.ExecuteAsync<int>(
                "select count(*)::int from \"CaseWorkflowForm\" where \"Guid\" = @guid::uuid",
                new DataParameter("guid", ProcessLibrary.PlatformHealthStartFormGuid))).Should().Be(1);
        }

        [Fact]
        public async Task PrcCasesAreSeededOnceWithoutChecklistItemsAndTheClosedOnesAreClosedAsync()
        {
            await SeedAsync();

            var open = await Db.ExecuteAsync<int>(
                "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-CLOSE-%'");

            open.Should().BeGreaterThan(0,
                "the demonstration seeder seeds the PRC cases on every database; nothing was found, so the seed was not applied");

            open.Should().Be(4);

            (await Db.ExecuteAsync<int>(
                    "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-REOPEN-%' and \"ClosedStatusId\" = 3 and \"ClosedDate\" is not null"))
                .Should().Be(2);

            (await Db.ExecuteAsync<int>(
                    "select count(*)::int from \"Case\" where \"CaseKeyValue\" like 'PRC-CLOSE-%' and \"ClosedStatusId\" = 0 and \"LockedUser\" is null and \"Locked\" = 0"))
                .Should().Be(4);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "CaseChecklistItem" i join "Case" c on c."Id" = i."CaseId" where c."CaseKeyValue" like 'PRC-%'
                                        """)).Should().Be(0);

            (await Db.ExecuteAsync<int>("""
                                        select count(*)::int from "Case" c join "Archive" a on a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
                                        where c."CaseKeyValue" like 'PRC-CLOSE-%' or c."CaseKeyValue" like 'PRC-REOPEN-%'
                                        """)).Should().Be(6);
        }
    }
}