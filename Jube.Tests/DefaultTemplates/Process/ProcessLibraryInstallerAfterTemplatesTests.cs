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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessLibraryInstallerAfterTemplatesTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProcessScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProcessScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task ATenantWithoutTheProcessLatchReceivesNothingFromTheInstallerAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await InstallAsync();

            (await scenario.DefinitionsAsync(tenant, true)).Should().BeEmpty();
        }

        [Fact]
        public async Task ATenantWithTheLatchTakesANewerTemplateThroughTheTemplateTableAsync()
        {
            var tenant = await scenario.NewTenantAsync();
            var fixture = await scenario.InsertFixtureTemplateAsync(Guid.NewGuid().ToString("N")[..8]);

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser", "Generation", "Version",
                                            "CreatedDate", "CreatedUser", "Deleted")
                                        VALUES (gen_random_uuid(), @tenant, 2, now() at time zone 'utc', 'Administrator', 0, 1, now() at time zone 'utc', 'Administrator', 0)
                                        """, ("tenant", tenant));

            await InstallAsync();

            (await scenario.VersionsAsync(tenant, fixture.Key)).Should().ContainSingle();

            await scenario.ExecuteAsync(
                "UPDATE \"DefaultProcessDefinition\" SET \"Content\" = \"Content\" || '<!-- newer -->' WHERE \"Key\" = @key",
                ("key", fixture.Key));

            await InstallAsync();

            var versions = await scenario.VersionsAsync(tenant, fixture.Key);

            versions.Should().HaveCount(2);
            versions[0].StatusId.Should().Be(6);
            versions[1].StatusId.Should().Be(3);
            versions[1].Content.Should().EndWith("<!-- newer -->");
        }

        [Fact]
        public async Task TheDemonstrationTenantStillReceivesTheExampleWiringAndTheTwoDraftsOnceAsync()
        {
            var tenant = await scenario.QueryAsync<int>("""
                                                        SELECT m."TenantRegistryId" FROM "EntityAnalysisModel" m
                                                        WHERE m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid AND coalesce(m."Deleted", 0) = 0
                                                        ORDER BY m."Id" LIMIT 1
                                                        """);

            await InstallAsync();
            var first = await WiringAsync(tenant);

            await InstallAsync();

            (await WiringAsync(tenant)).Should().Be(first);

            var drafts = (await scenario.DefinitionsAsync(tenant)).Where(w =>
                    w.DefinitionKey is ProcessLibrary.AskJoobyQuestionDraftKey
                        or ProcessLibrary.FlaggedTransactionDraftKey)
                .ToList();

            drafts.Should().HaveCount(2);
            drafts.Should().OnlyContain(o => o.DefaultTemplateGuid == null);
        }

        [Fact]
        public async Task AProvisionedVersionIsRecognisedAsInstallerOwnedByTheRuleTheSubmitPathUsesAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);

            foreach (var definition in await scenario.DefinitionsAsync(tenant))
            {
                var version =
                    (await scenario.VersionsAsync(tenant, definition.DefinitionKey, definition.KindId)).Single();

                version.SubmittedUser.Should().Be(ProcessLibraryInstaller.Installer);
                version.DecisionReason.Should().StartWith(ProcessLibraryInstaller.InstalledReasonPrefix);
            }
        }

        private async Task<int> InstallAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await new ProcessLibraryInstaller(dbContext,
                new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                TestLog.NoOp).InstallAsync();
        }

        private Task<string> WiringAsync(int tenant)
        {
            return scenario.QueryAsync<string>("""
                                               SELECT (SELECT count(*) FROM "ProcessBinding" WHERE "TenantRegistryId" = @tenant)::text || '/' ||
                                                   (SELECT count(*) FROM "ProcessHook" WHERE "TenantRegistryId" = @tenant)::text || '/' ||
                                                   (SELECT count(*) FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefaultTemplateGuid" IS NULL AND "Deleted" = 0)::text
                                               """, ("tenant", tenant));
        }
    }
}