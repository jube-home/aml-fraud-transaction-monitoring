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
    public sealed class DefaultProcessCopyTests(DatabaseFixture fx) : IAsyncLifetime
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
        public async Task ProvisionIntoAnEmptyTenantWritesEveryTemplateAsAnApprovedFirstVersionAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            var outcome = await scenario.ProvisionAsync(tenant);

            outcome.GetProperty("copied").GetInt32().Should().Be(scenario.TemplateCount);

            var definitions = await scenario.DefinitionsAsync(tenant);

            definitions.Should().HaveCount(scenario.TemplateCount);

            foreach (var template in DefaultProcessTemplateSource.Rows())
            {
                var versions = await scenario.VersionsAsync(tenant, template.Key, template.KindId);
                var version = versions.Should().ContainSingle().Subject;

                version.VersionNumber.Should().Be(1);
                version.StatusId.Should().Be(3);
                version.SubmittedUser.Should().Be(ProcessLibraryInstaller.Installer);
                version.DecidedUser.Should().Be(ProcessLibraryInstaller.Installer);
                version.DecisionReason.Should()
                    .Be($"{ProcessLibraryInstaller.InstalledReasonPrefix} {template.Description}");
                version.RequiredPermissionsJson.Should().Be("[]");
                version.Content.Should().Be(template.Content);
                version.ContentHash.Should().Be(template.ContentHash);
            }
        }

        [Fact]
        public async Task TheCopyEqualsWhatTheInstallerWroteColumnForColumnAsync()
        {
            var installed = await scenario.NewTenantAsync();
            var provisioned = await scenario.NewTenantAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await new ProcessLibraryInstaller(dbContext,
                    new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                    TestLog.NoOp).InstallTenantAsync(installed);
            }

            await scenario.ProvisionAsync(provisioned);

            var byInstaller = await ProjectionAsync(installed);
            var bySql = await ProjectionAsync(provisioned);

            bySql.Should().Equal(byInstaller);
            bySql.Should().HaveCount(scenario.TemplateCount);
        }

        [Fact]
        public async Task TheDefinitionGuidIsTheTenantGenerationAndTemplateHashedAndTheMarkerIsTheTemplateGuidAsync()
        {
            var first = await scenario.NewTenantAsync();
            var second = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(first);
            await scenario.ProvisionAsync(second);

            var firstDefinitions = await scenario.DefinitionsAsync(first);
            var secondDefinitions = await scenario.DefinitionsAsync(second);

            foreach (var template in DefaultProcessTemplateSource.Rows())
            {
                var definition = firstDefinitions.Single(s => s.DefinitionKey == template.Key);

                definition.DefaultTemplateGuid.Should().Be(template.Guid);
                definition.Guid.Should().Be(await scenario.QueryAsync<Guid>(
                    "SELECT md5('jube-default:' || @tenant::text || ':0:' || @template::text)::uuid",
                    ("tenant", first), ("template", template.Guid)));
            }

            firstDefinitions.Select(s => s.Guid).Intersect(secondDefinitions.Select(s => s.Guid)).Should().BeEmpty();
        }

        [Fact]
        public async Task ADefinitionKeyTheTenantAuthoredItselfIsSkippedAndReportedAndTheRestAreInstalledAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ExecuteAsync("""
                                        WITH d AS (
                                            INSERT INTO "ProcessDefinition" ("Guid", "TenantRegistryId", "DefinitionKey", "KindId", "Name", "CreatedDate", "CreatedUser", "Deleted")
                                            VALUES (gen_random_uuid(), @tenant, 'decision-review', 1, 'My own review', now() at time zone 'utc', 'zz-default-process-author', 0)
                                            RETURNING "Id")
                                        INSERT INTO "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber", "StatusId", "Content", "ContentHash", "GuardVersion",
                                            "SubmittedUser", "DecidedUser", "DecisionReason", "CreatedDate", "CreatedUser", "Deleted")
                                        SELECT d."Id", 1, 3, '<own/>', 'own', 1, 'priya', 'sam', 'Approved.', now() at time zone 'utc', 'priya', 0 FROM d
                                        """, ("tenant", tenant));

            var outcome = await scenario.ProvisionAsync(tenant);

            outcome.GetProperty("copied").GetInt32().Should().Be(scenario.TemplateCount - 1);
            outcome.GetProperty("skipped").GetArrayLength().Should().Be(1);

            var own = (await scenario.DefinitionsAsync(tenant)).Single(s => s.DefinitionKey == "decision-review");

            own.Name.Should().Be("My own review");
            own.DefaultTemplateGuid.Should().BeNull();
            (await scenario.VersionsAsync(tenant, "decision-review")).Should().ContainSingle()
                .Which.Content.Should().Be("<own/>");
        }

        [Fact]
        public async Task ADefinitionTheOldInstallerWroteIsAdoptedWithoutADuplicateOrANewVersionAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await new ProcessLibraryInstaller(dbContext,
                    new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                    TestLog.NoOp).InstallTenantAsync(tenant);
            }

            (await scenario.DefinitionsAsync(tenant)).Should().OnlyContain(o => o.DefaultTemplateGuid == null);

            var outcome = await scenario.ProvisionAsync(tenant);

            outcome.GetProperty("copied").GetInt32().Should().Be(0);
            outcome.GetProperty("replaced").GetInt32().Should().Be(0);

            var definitions = await scenario.DefinitionsAsync(tenant);

            definitions.Should().HaveCount(scenario.TemplateCount);
            definitions.Should().OnlyContain(o => o.DefaultTemplateGuid != null);

            foreach (var definition in definitions)
            {
                (await scenario.VersionsAsync(tenant, definition.DefinitionKey, definition.KindId)).Should()
                    .ContainSingle();
            }
        }

        [Fact]
        public async Task ProvisioningTwiceCopiesNothingTheSecondTimeAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            var again = await scenario.ProvisionAsync(tenant);

            again.GetProperty("copied").GetInt32().Should().Be(0);
            (await scenario.DefinitionsAsync(tenant)).Should().HaveCount(scenario.TemplateCount);
        }

        [Fact]
        public async Task ALocalisedNameAndDescriptionAreWrittenWhileTheKeyAndTheMarkerPrefixStayAsync()
        {
            var tenant = await scenario.NewTenantAsync();
            const string names =
                "{\"escalate-on-breach\":{\"Name\":\"Escalader en cas de manquement\",\"Description\":\"Une tache pour le role.\"}}";

            await scenario.ProvisionAsync(tenant, names: names);

            var definition =
                (await scenario.DefinitionsAsync(tenant)).Single(s => s.DefinitionKey == "escalate-on-breach");

            definition.Name.Should().Be("Escalader en cas de manquement");

            (await scenario.VersionsAsync(tenant, "escalate-on-breach")).Single().DecisionReason.Should()
                .Be($"{ProcessLibraryInstaller.InstalledReasonPrefix} Une tache pour le role.");
        }

        [Fact]
        public async Task TheDecisionTableIsCopiedWithItsKindAndNoProcessTypeAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);

            var table = (await scenario.DefinitionsAsync(tenant)).Single(s => s.DefinitionKey == "review_routing");

            table.KindId.Should().Be(2);
            table.ProcessTypeId.Should().BeNull();
            (await scenario.VersionsAsync(tenant, "review_routing", 2)).Single().RunAsUser.Should().BeNull();
        }

        [Fact]
        public async Task AProvisionForATenantThatDoesNotExistFailsAndWritesNothingAsync()
        {
            var call = async () => await scenario.ProvisionAsync(int.MaxValue);

            await call.Should().ThrowAsync<Npgsql.PostgresException>();
            (await scenario.QueryAsync<int>(
                    "SELECT count(*)::int FROM \"ProcessDefinition\" WHERE \"TenantRegistryId\" = @tenant",
                    ("tenant", int.MaxValue)))
                .Should().Be(0);
        }

        private async Task<string[]> ProjectionAsync(int tenant)
        {
            var definitions = await scenario.DefinitionsAsync(tenant);
            var rows = new System.Collections.Generic.List<string>();

            foreach (var definition in definitions.OrderBy(o => o.KindId)
                         .ThenBy(o => o.DefinitionKey, StringComparer.Ordinal))
            {
                var version =
                    (await scenario.VersionsAsync(tenant, definition.DefinitionKey, definition.KindId)).Single();

                rows.Add(string.Join("|", definition.KindId, definition.DefinitionKey, definition.Name,
                    definition.ProcessTypeId, definition.CreatedUser, definition.Deleted, version.VersionNumber,
                    version.StatusId, version.ContentHash, version.GuardVersion, version.HistoryTimeToLiveDays,
                    version.TopicsJson, version.CalledKeysJson, version.DecisionKeysJson, version.RunAsUser,
                    version.RequiredPermissionsJson, version.SubmittedUser, version.DecidedUser, version.DecisionReason,
                    version.CreatedUser, version.Deleted, version.SubmittedDate is not null,
                    version.DecidedDate is not null,
                    version.Content.Length));
            }

            return [.. rows];
        }
    }
}