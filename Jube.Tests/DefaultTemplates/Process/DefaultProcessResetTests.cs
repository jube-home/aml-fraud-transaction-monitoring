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
using Jube.Service.Process.Library;
using Jube.Service.Process;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProcessResetTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Key = "request-information";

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
        public async Task ResetIsANoOpWhenEveryDefinitionIsAsShippedAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            var before = await SnapshotAsync(tenant);

            var outcome = await scenario.ResetAsync(tenant);

            outcome.GetProperty("copied").GetInt32().Should().Be(0);
            outcome.GetProperty("replaced").GetInt32().Should().Be(0);
            outcome.GetProperty("kept").GetArrayLength().Should().Be(0);
            (await SnapshotAsync(tenant)).Should().Be(before);
        }

        [Fact]
        public async Task ANewerTemplateIsTakenAsANewApprovedVersionAndTheOldOneIsSupersededAsync()
        {
            var tenant = await scenario.NewTenantAsync();
            var fixture = await scenario.InsertFixtureTemplateAsync(Guid.NewGuid().ToString("N")[..8]);

            await scenario.ProvisionAsync(tenant);

            await scenario.ExecuteAsync(
                "UPDATE \"DefaultProcessDefinition\" SET \"ContentHash\" = 'newer' WHERE \"Key\" = @key",
                ("key", fixture.Key));

            var outcome = await scenario.ResetAsync(tenant);

            outcome.GetProperty("replaced").GetInt32().Should().Be(1);

            var versions = await scenario.VersionsAsync(tenant, fixture.Key);

            versions.Should().HaveCount(2);
            versions[0].StatusId.Should().Be(6);
            versions[1].StatusId.Should().Be(3);
            versions[1].VersionNumber.Should().Be(2);
            versions[1].ContentHash.Should().Be("newer");
        }

        [Fact]
        public async Task AVersionAPersonEditedIsKeptAndReportedAndGetsNoNewVersionAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 6
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = @key AND "Deleted" = 0);
                                        INSERT INTO "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber", "StatusId", "Content", "ContentHash", "GuardVersion",
                                            "SubmittedUser", "DecidedUser", "DecisionReason", "CreatedDate", "CreatedUser", "Deleted")
                                        SELECT d."Id", 2, 3, '<edited/>', 'edited', 1, 'priya', 'sam', 'Approved.', now() at time zone 'utc', 'priya', 0
                                        FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = @tenant AND d."DefinitionKey" = @key AND d."Deleted" = 0
                                        """, ("tenant", tenant), ("key", Key));

            var outcome = await scenario.ResetAsync(tenant);

            outcome.GetProperty("kept").GetArrayLength().Should().Be(1);
            outcome.GetProperty("replaced").GetInt32().Should().Be(0);

            var versions = await scenario.VersionsAsync(tenant, Key);

            versions.Should().HaveCount(2);
            versions[1].Content.Should().Be("<edited/>");
        }

        [Fact]
        public async Task AVersionAPersonSuspendedIsKeptAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 7, "DecidedUser" = 'priya', "DecisionReason" = 'Suspended while we investigate.'
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = @key AND "Deleted" = 0)
                                        """, ("tenant", tenant), ("key", Key));

            var outcome = await scenario.ResetAsync(tenant);

            outcome.GetProperty("kept").GetArrayLength().Should().Be(1);
            (await scenario.VersionsAsync(tenant, Key)).Should().ContainSingle().Which.StatusId.Should().Be(7);
        }

        [Fact]
        public async Task AVersionTheCatalogueSuspendedForTheGuardIsReplacedByANewApprovedOneAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 7, "DecisionReason" = @reason
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = @key AND "Deleted" = 0)
                                        """, ("tenant", tenant), ("key", Key),
                ("reason", ProcessCatalogueReconciler.HashMismatchReason));

            var outcome = await scenario.ResetAsync(tenant);

            outcome.GetProperty("replaced").GetInt32().Should().Be(1);

            var versions = await scenario.VersionsAsync(tenant, Key);

            versions.Should().HaveCount(2);
            versions[1].StatusId.Should().Be(3);
            versions[1].DecisionReason.Should().StartWith(ProcessLibraryInstaller.InstalledReasonPrefix);
        }

        [Fact]
        public async Task ADefinitionTheTenantDeletedComesBackUnderTheNextGenerationAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinition" SET "Deleted" = 1, "DeletedDate" = now() at time zone 'utc', "DeletedUser" = 'priya'
                                        WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = @key
                                        """, ("tenant", tenant), ("key", Key));

            var outcome = await scenario.ResetAsync(tenant, generation: 1);

            outcome.GetProperty("copied").GetInt32().Should().Be(1);

            var all = (await scenario.DefinitionsAsync(tenant, true)).Where(w => w.DefinitionKey == Key).ToList();

            all.Should().HaveCount(2);
            all.Count(c => c.Deleted == 0).Should().Be(1);
            all.Select(s => s.Guid).Distinct().Should().HaveCount(2);
        }

        [Fact]
        public async Task ADefinitionTheTenantAuthoredIsUntouchedByteForByteAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ExecuteAsync("""
                                        WITH d AS (
                                            INSERT INTO "ProcessDefinition" ("Guid", "TenantRegistryId", "DefinitionKey", "KindId", "Name", "CreatedDate", "CreatedUser", "Deleted")
                                            VALUES (gen_random_uuid(), @tenant, 'zz-own-process', 1, 'Own', now() at time zone 'utc', 'zz-default-process-author', 0)
                                            RETURNING "Id")
                                        INSERT INTO "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber", "StatusId", "Content", "ContentHash", "GuardVersion",
                                            "SubmittedUser", "DecidedUser", "DecisionReason", "CreatedDate", "CreatedUser", "Deleted")
                                        SELECT d."Id", 1, 3, '<own/>', 'own', 1, 'priya', 'sam', 'Approved.', now() at time zone 'utc', 'priya', 0 FROM d
                                        """, ("tenant", tenant));

            await scenario.ProvisionAsync(tenant);
            var before = await AuthoredAsync(tenant);

            await scenario.ResetAsync(tenant);

            (await AuthoredAsync(tenant)).Should().Be(before);
        }

        [Fact]
        public async Task ResetNeverTouchesTheWiringOrTheRuntimeOfTheTenantAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        INSERT INTO "ProcessBinding" ("Guid", "TenantRegistryId", "EntityKindId", "EntityGuid", "DecisionKindId", "DefinitionKey", "ModeId",
                                            "VariableMappingJson", "ReEntrant", "Enabled", "RequiredApprovers", "AllowOutside", "CreatedDate", "CreatedUser", "Deleted")
                                        VALUES (gen_random_uuid(), @tenant, 4, gen_random_uuid(), 1, 'decision-review', 2, '{}', false, true, 1, true,
                                            now() at time zone 'utc', 'zz-default-process-author', 0)
                                        """, ("tenant", tenant));

            var before = await WiringAsync(tenant);

            await scenario.ExecuteAsync(
                "UPDATE \"ProcessDefinitionVersion\" SET \"ContentHash\" = 'old' WHERE \"ProcessDefinitionId\" IN (SELECT \"Id\" FROM \"ProcessDefinition\" WHERE \"TenantRegistryId\" = @tenant)",
                ("tenant", tenant));
            await scenario.ResetAsync(tenant);

            (await WiringAsync(tenant)).Should().Be(before);
        }

        [Fact]
        public async Task ResetInOneTenantChangesNoRowOfAnotherTenantAsync()
        {
            var first = await scenario.NewTenantAsync();
            var second = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(first);
            await scenario.ProvisionAsync(second);
            await scenario.ExecuteAsync(
                "UPDATE \"ProcessDefinitionVersion\" SET \"ContentHash\" = 'old' WHERE \"ProcessDefinitionId\" IN (SELECT \"Id\" FROM \"ProcessDefinition\" WHERE \"TenantRegistryId\" = @tenant)",
                ("tenant", first));

            var before = await SnapshotAsync(second);

            await scenario.ResetAsync(first);

            (await SnapshotAsync(second)).Should().Be(before);
            (await scenario.VersionsAsync(first, Key)).Should().HaveCount(2);
        }

        [Fact]
        public async Task ResetNeverRemovesARowAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync(
                "UPDATE \"ProcessDefinitionVersion\" SET \"ContentHash\" = 'old' WHERE \"ProcessDefinitionId\" IN (SELECT \"Id\" FROM \"ProcessDefinition\" WHERE \"TenantRegistryId\" = @tenant)",
                ("tenant", tenant));

            var definitions = (await scenario.DefinitionsAsync(tenant, true)).Count;
            var versions = await scenario.QueryAsync<int>(
                "SELECT count(*)::int FROM \"ProcessDefinitionVersion\" v JOIN \"ProcessDefinition\" d ON d.\"Id\" = v.\"ProcessDefinitionId\" WHERE d.\"TenantRegistryId\" = @tenant",
                ("tenant", tenant));

            await scenario.ResetAsync(tenant);

            (await scenario.DefinitionsAsync(tenant, true)).Count.Should().BeGreaterThanOrEqualTo(definitions);
            (await scenario.QueryAsync<int>(
                "SELECT count(*)::int FROM \"ProcessDefinitionVersion\" v JOIN \"ProcessDefinition\" d ON d.\"Id\" = v.\"ProcessDefinitionId\" WHERE d.\"TenantRegistryId\" = @tenant",
                ("tenant", tenant))).Should().BeGreaterThanOrEqualTo(versions);
        }

        [Fact]
        public async Task ThePreviewCountsPristineEditedAndMissingAsync()
        {
            var tenant = await scenario.NewTenantAsync();

            await scenario.ProvisionAsync(tenant);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 7, "DecidedUser" = 'priya', "DecisionReason" = 'Suspended.'
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = @key AND "Deleted" = 0);
                                        UPDATE "ProcessDefinition" SET "Deleted" = 1 WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = 'triage-new-case'
                                        """, ("tenant", tenant), ("key", Key));

            var preview = await scenario.PreviewAsync(tenant);

            preview.GetProperty("templates").GetInt32().Should().Be(scenario.TemplateCount);
            preview.GetProperty("edited").GetInt32().Should().Be(1);
            preview.GetProperty("missing").GetInt32().Should().Be(1);
            preview.GetProperty("pristine").GetInt32().Should().Be(scenario.TemplateCount - 2);
        }

        private Task<string> SnapshotAsync(int tenant)
        {
            return scenario.QueryAsync<string>("""
                                               SELECT md5(coalesce(string_agg(d."DefinitionKey" || '|' || d."Name" || '|' || d."Guid"::text || '|' || d."Deleted"::text || '|' ||
                                                   v."VersionNumber"::text || '|' || v."StatusId"::text || '|' || v."ContentHash" || '|' || coalesce(v."DecisionReason", ''), ';'
                                                   ORDER BY d."DefinitionKey", v."VersionNumber"), ''))
                                               FROM "ProcessDefinition" d JOIN "ProcessDefinitionVersion" v ON v."ProcessDefinitionId" = d."Id"
                                               WHERE d."TenantRegistryId" = @tenant
                                               """, ("tenant", tenant));
        }

        private Task<string> AuthoredAsync(int tenant)
        {
            return scenario.QueryAsync<string>("""
                                               SELECT md5(coalesce(string_agg(d."DefinitionKey" || '|' || d."Name" || '|' || d."Guid"::text || '|' || d."Deleted"::text || '|' ||
                                                   coalesce(d."DefaultTemplateGuid"::text, '') || '|' || v."VersionNumber"::text || '|' || v."StatusId"::text || '|' ||
                                                   v."Content" || '|' || v."ContentHash", ';' ORDER BY d."DefinitionKey", v."VersionNumber"), ''))
                                               FROM "ProcessDefinition" d JOIN "ProcessDefinitionVersion" v ON v."ProcessDefinitionId" = d."Id"
                                               WHERE d."TenantRegistryId" = @tenant AND d."DefaultTemplateGuid" IS NULL
                                               """, ("tenant", tenant));
        }

        private Task<string> WiringAsync(int tenant)
        {
            return scenario.QueryAsync<string>("""
                                               SELECT md5(coalesce(string_agg(b::text, ';' ORDER BY b."Id"), ''))
                                               FROM "ProcessBinding" b WHERE b."TenantRegistryId" = @tenant
                                               """, ("tenant", tenant));
        }
    }
}