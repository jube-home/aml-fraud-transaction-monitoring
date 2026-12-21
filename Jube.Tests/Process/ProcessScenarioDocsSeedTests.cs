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

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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

namespace Jube.Test.Process
{
    [Collection("Database")]
    [Trait("Category", "ProcessDocs")]
    public sealed partial class ProcessScenarioDocsSeedTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Workflow = "Detailed Account Financial Transactions Cases";

        private static readonly string[] closedOnSeed = ["PRC-REOPEN-1", "PRC-REOPEN-2"];

        private DbContext? context;

        private DbContext Db => context!;

        public static IEnumerable<object[]> Slugs()
        {
            return ProcessScenarioCatalogue.All.Select(s => new object[] { s.Slug });
        }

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

        private async Task<int?> PrepareAsync()
        {
            var tenant = await Db.ExecuteAsync<int?>("""
                                                     select m."TenantRegistryId" from "EntityAnalysisModel" m
                                                     where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid and coalesce(m."Deleted", 0) = 0
                                                     """);

            if (tenant is null)
            {
                return null;
            }

            await new ProcessLibraryInstaller(Db, new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                    TestLog.NoOp)
                .InstallTenantAsync(tenant.Value);

            await new ProcessDemonstrationSeeder(Db).SeedAsync();

            return tenant;
        }

        private Task<int> CountAsync(string sql, params DataParameter[] parameters)
        {
            return Db.ExecuteAsync<int>(sql, parameters);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public async Task EveryCaseAScenarioPageNamesIsSeededInTheWorkflowAndInTheStateThePageStartsFromAsync(
            string slug)
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            var keys = CaseKeyPattern()
                .Matches(ProcessScenarioDocsTests.Page(slug)).Select(m => m.Value).Distinct()
                .ToArray();

            foreach (var key in keys)
            {
                var closed = closedOnSeed.Contains(key);

                (await CountAsync("""
                                  select count(*)::int from "Case" c join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                                  where w."Name" = @workflow and c."CaseKeyValue" = @key
                                    and (c."ClosedStatusId" <> 0) = @closed
                                  """, new DataParameter("workflow", Workflow), new DataParameter("key", key),
                    new DataParameter("closed", closed))).Should().Be(1, $"{slug}: {key}");
            }
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public async Task EverySignerAScenarioNamesIsAnActiveUserOfTheDemonstrationTenantWithAPermittedRoleAsync(
            string slug)
        {
            var tenant = await PrepareAsync();

            tenant.Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            foreach (var signer in ProcessScenarioCatalogue.All.Single(s => s.Slug == slug).Signers)
            {
                (await CountAsync("""
                                  select count(*)::int from "UserRegistry" u
                                  join "UserInTenant" t on t."User" = u."Name" and t."TenantRegistryId" = @tenant
                                  join "RoleRegistry" r on r."Guid" = u."RoleRegistryGuid" and coalesce(r."Deleted", 0) = 0
                                  where u."Name" = @name and u."Active" = 1 and coalesce(u."Deleted", 0) = 0
                                    and (select count(*) from "RoleRegistryPermission" p where p."RoleRegistryId" = r."Id"
                                         and coalesce(p."Deleted", 0) = 0) > 0
                                  """, new DataParameter("tenant", tenant.GetValueOrDefault()),
                        new DataParameter("name", signer)))
                    .Should().Be(1, $"{slug}: {signer}");
            }
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public async Task EveryProcessAScenarioNamesIsInstalledForTheTenantAndWasApprovedOnInstallAsync(string slug)
        {
            var tenant = await PrepareAsync();

            tenant.Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            foreach (var key in ProcessScenarioCatalogue.All.Single(s => s.Slug == slug).Processes)
            {
                (await CountAsync("""
                                  select count(distinct d."Id")::int from "ProcessDefinition" d
                                  join "ProcessDefinitionVersion" v on v."ProcessDefinitionId" = d."Id" and v."StatusId" in (3, 6, 7) and v."DecidedUser" is not null
                                  where d."TenantRegistryId" = @tenant and d."DefinitionKey" = @key
                                  """, new DataParameter("tenant", tenant.GetValueOrDefault()),
                        new DataParameter("key", key)))
                    .Should().Be(1, $"{slug}: {key}");
            }
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EverySeededStartOfAScenarioCaseHasItsProcessInTheLibrary(string slug)
        {
            var scenario = ProcessScenarioCatalogue.All.Single(s => s.Slug == slug);

            foreach (var start in ProcessScenarioCatalogue.Starts.Where(s => scenario.Cases.Contains(s.CaseKeyValue)))
            {
                ProcessLibrary.Definitions.Select(d => d.Key).Should()
                    .Contain(start.Process, $"{slug}: {start.CaseKeyValue}");
            }
        }

        [GeneratedRegex(@"PRC-[A-Z]+-\d+")]
        private static partial Regex CaseKeyPattern();
    }
}