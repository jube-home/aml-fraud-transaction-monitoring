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
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultVisualisationSeedParityTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Tree = """
                                    WITH reg AS (
                                        SELECT r."Id", r."Guid", r."Name", r."Description", r."Active", r."Locked", r."Columns", r."ColumnWidth", r."RowHeight",
                                               r."Version", r."ContextKindId", coalesce(r."Deleted", 0) AS "Deleted", t."Key" AS tkey, t."SortOrder"
                                        FROM "VisualisationRegistry" r
                                        JOIN "DefaultVisualisationRegistry" t ON t."Guid" = r."DefaultTemplateGuid"
                                        WHERE r."TenantRegistryId" = @tenant AND coalesce(r."Deleted", 0) = 0 AND t."Key" NOT LIKE 'ZzTestFx%')
                                    SELECT concat_ws('|', 'R', reg.tkey, reg."SortOrder", reg."Name", reg."Description", reg."Active", reg."Locked", reg."Columns",
                                               reg."ColumnWidth", reg."RowHeight", reg."Version", reg."ContextKindId", reg."Deleted",
                                               (SELECT count(*) FROM "VisualisationRegistryRole" g WHERE g."VisualisationRegistryGuid" = reg."Guid" AND g."Deleted" = 0))
                                    FROM reg
                                    UNION ALL
                                    SELECT concat_ws('|', 'P', tp."Key", p."Name", p."Description", p."Active", p."Locked", p."Version", p."DataTypeId", p."DefaultValue",
                                               p."Required", coalesce(p."Deleted", 0))
                                    FROM reg JOIN "VisualisationRegistryParameter" p ON p."VisualisationRegistryId" = reg."Id"
                                    JOIN "DefaultVisualisationRegistryParameter" tp ON md5('jube-default:' || @tenant::text || ':0:' || tp."Guid"::text)::uuid = p."Guid"
                                    UNION ALL
                                    SELECT concat_ws('|', 'D', td."Key", d."Name", d."Description", d."Active", d."Locked", d."Version", d."Priority", d."IncludeGrid",
                                               d."ColumnSpan", d."RowSpan", d."ColumnStart", d."RowStart", d."DisplayKindId", coalesce(d."Deleted", 0),
                                               md5(d."Command"), md5(coalesce(d."TemplateText", '')))
                                    FROM reg JOIN "VisualisationRegistryDatasource" d ON d."VisualisationRegistryId" = reg."Id"
                                    JOIN "DefaultVisualisationRegistryDatasource" td ON md5('jube-default:' || @tenant::text || ':0:' || td."Guid"::text)::uuid = d."Guid"
                                    UNION ALL
                                    SELECT concat_ws('|', 'S', td."Key", s."Ordinal", s."Name", s."DataTypeId", s."RoleId", s."RoleOrder", s."GridHidden", s."Deleted")
                                    FROM reg JOIN "VisualisationRegistryDatasource" d ON d."VisualisationRegistryId" = reg."Id"
                                    JOIN "DefaultVisualisationRegistryDatasource" td ON md5('jube-default:' || @tenant::text || ':0:' || td."Guid"::text)::uuid = d."Guid"
                                    JOIN "VisualisationRegistryDatasourceSeries" s ON s."VisualisationRegistryDatasourceId" = d."Id"
                                    ORDER BY 1
                                    """;

        private static readonly SeededLibrary library = SeededVisualisationSource.Load();

        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task TheSeededDemonstrationCopyEqualsAFreshRuntimeCopyColumnForColumnAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var snapshot = await SeededDatabaseSnapshot.LoadAsync(dbContext);

            await using (var runtime = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(runtime, scenario.A.User)).ProvisionAsync(1);
            }

            var seeded = await TreeAsync(snapshot.TenantId);
            var provisioned = await TreeAsync(scenario.A.TenantId);

            seeded.Should().NotBeEmpty();
            seeded.Count(l => l.StartsWith("R|", System.StringComparison.Ordinal)).Should()
                .Be(library.Registries.Count);
            seeded.Count(l => l.StartsWith("D|", System.StringComparison.Ordinal)).Should()
                .Be(library.Datasources.Count());
            seeded.Count(l => l.StartsWith("P|", System.StringComparison.Ordinal)).Should()
                .Be(library.Parameters.Count());
            provisioned.Should().Equal(seeded);
        }

        [Fact]
        public async Task EveryCopyOfTheDemonstrationTenantHoldsExactlyOneGrantAndNoCopyIsSharedWithAnotherTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var snapshot = await SeededDatabaseSnapshot.LoadAsync(dbContext);

            await using (var runtime = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(runtime, scenario.A.User)).ProvisionAsync(1);
            }

            var seeded = await TreeAsync(snapshot.TenantId);

            seeded.Where(l => l.StartsWith("R|", System.StringComparison.Ordinal))
                .Where(l => !l.EndsWith("|1", System.StringComparison.Ordinal)).Should().BeEmpty();

            var shared = await scenario.QueryAsync<long>("""
                                                         SELECT count(*) FROM (
                                                             SELECT "Guid" FROM "VisualisationRegistry" WHERE "Name" NOT LIKE 'ZzTest%' GROUP BY "Guid" HAVING count(*) > 1
                                                             UNION ALL
                                                             SELECT "Guid" FROM "VisualisationRegistryDatasource" GROUP BY "Guid" HAVING count(*) > 1
                                                             UNION ALL
                                                             SELECT "Guid" FROM "VisualisationRegistryParameter" GROUP BY "Guid" HAVING count(*) > 1) x
                                                         """);

            shared.Should().Be(0);
        }

        private async Task<List<string>> TreeAsync(int tenantId)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(Tree, connection);
            command.CommandTimeout = 120;
            command.Parameters.AddWithValue("tenant", tenantId);

            var lines = new List<string>();

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lines.Add(reader.GetString(0));
            }

            return lines;
        }
    }
}