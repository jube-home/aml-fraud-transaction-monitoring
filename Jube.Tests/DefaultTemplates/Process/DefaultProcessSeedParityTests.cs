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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProcessSeedParityTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string DemonstrationTenant = """
                                                   SELECT m."TenantRegistryId" FROM "EntityAnalysisModel" m
                                                   WHERE m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid AND coalesce(m."Deleted", 0) = 0
                                                   ORDER BY m."Id" LIMIT 1
                                                   """;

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
        public async Task
            TheDemonstrationTenantHoldsEveryTemplateAndTheProcessLatchWithoutTheCatalogueJobEverHavingRunAsync()
        {
            var tenant = await scenario.QueryAsync<int>(DemonstrationTenant);

            tenant.Should().BeGreaterThan(0);
            (await scenario.LatchAsync(tenant)).Should().NotBeNull();

            var keys = (await scenario.DefinitionsAsync(tenant)).Where(w => w.DefaultTemplateGuid != null)
                .Select(s => s.DefinitionKey).ToList();

            keys.Should().BeEquivalentTo(DefaultProcessTemplateSource.Rows().Select(s => s.Key));
        }

        [Fact]
        public async Task TheSeedPathAndTheRuntimePathProduceEqualTreesAsync()
        {
            var demonstration = await scenario.QueryAsync<int>(DemonstrationTenant);
            var runtime = await scenario.NewTenantAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await new ProcessDefinitionRepository(dbContext, runtime, "Administrator").InsertDefaultsAsync("{}", 0);
            }

            var fromSeed = await ProjectionAsync(demonstration);
            var fromQuery = await ProjectionAsync(runtime);

            fromQuery.Should().Equal(fromSeed);
        }

        [Fact]
        public async Task RunningTheSeedASecondTimeInsertsNothingAsync()
        {
            var demonstration = await scenario.QueryAsync<int>(DemonstrationTenant);
            var before = await CountsAsync(demonstration);

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var transaction = await connection.BeginTransactionAsync();
            await using var command = new NpgsqlCommand(
                SeedScript.ComposeProvisioningDefaultProcesses(SeedScript.Read("ProvisionDefaultProcesses")),
                connection, transaction);

            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();

            (await CountsAsync(demonstration)).Should().Be(before);
        }

        private Task<string> CountsAsync(int tenant)
        {
            return scenario.QueryAsync<string>("""
                                               SELECT (SELECT count(*) FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant)::text || '/' ||
                                                   (SELECT count(*) FROM "ProcessDefinitionVersion" v JOIN "ProcessDefinition" d ON d."Id" = v."ProcessDefinitionId" WHERE d."TenantRegistryId" = @tenant)::text || '/' ||
                                                   (SELECT count(*) FROM "DefaultProvision" WHERE "TenantRegistryId" = @tenant AND "DefaultAreaId" = 2)::text
                                               """, ("tenant", tenant));
        }

        private async Task<string[]> ProjectionAsync(int tenant)
        {
            var definitions = (await scenario.DefinitionsAsync(tenant)).Where(w => w.DefaultTemplateGuid != null)
                .OrderBy(o => o.KindId).ThenBy(o => o.DefinitionKey, System.StringComparer.Ordinal);

            var rows = new System.Collections.Generic.List<string>();

            foreach (var definition in definitions)
            {
                var version =
                    (await scenario.VersionsAsync(tenant, definition.DefinitionKey, definition.KindId)).First();

                rows.Add(string.Join("|", definition.KindId, definition.DefinitionKey, definition.Name,
                    definition.ProcessTypeId, definition.DefaultTemplateGuid, definition.CreatedUser,
                    version.VersionNumber, version.StatusId, version.ContentHash, version.GuardVersion,
                    version.TopicsJson, version.CalledKeysJson, version.DecisionKeysJson, version.RunAsUser,
                    version.SubmittedUser, version.DecidedUser, version.DecisionReason));
            }

            return [.. rows];
        }
    }
}