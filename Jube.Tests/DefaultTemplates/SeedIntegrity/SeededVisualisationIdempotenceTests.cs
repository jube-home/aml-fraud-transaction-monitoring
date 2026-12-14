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
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Jube.Test.Infrastructure.Transient;
using Xunit;
using System.Threading.Tasks;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Infrastructure.DatabaseFixture;
using Npgsql;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class SeededVisualisationIdempotenceTests(DatabaseFixture fx)
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private const string Fingerprint = """
                                       select concat_ws(',',
                                           (select count(*) from "VisualisationRegistry"),
                                           (select count(*) from "VisualisationRegistryParameter"),
                                           (select count(*) from "VisualisationRegistryDatasource"),
                                           (select count(*) from "VisualisationRegistryDatasourceSeries"),
                                           (select count(*) from "VisualisationRegistryRole"),
                                           (select count(*) from "SeedProvenance"))
                                       """;

    public static TheoryData<string> Files()
    {
        var data = new TheoryData<string> { SeededVisualisationSource.ProvisionSeed };

        return data;
    }

    private static async Task<string> TextAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.CommandTimeout = 600;

        return Convert.ToString(await command.ExecuteScalarAsync(),
            System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }

    [Theory]
    [MemberData(nameof(Files))]
    public async Task ApplyingTheProvisionSeedAgainAddsNoRowToTheLibraryTablesOrTheProvenanceAsync(string file)
    {
        await using var connection = new NpgsqlConnection(fx.ConnectionString);
        await TransientStep.OpenAsync(connection);
        await using var transaction = await connection.BeginTransactionAsync();

        var before = await TextAsync(connection, Fingerprint);

        await using (var command =
                     new NpgsqlCommand(SeedScript.ComposeProvisioningDefaultVisualisations(SeedScript.Read(file)),
                         connection))
        {
            command.CommandTimeout = 600;
            await command.ExecuteNonQueryAsync();
        }

        (await TextAsync(connection, Fingerprint)).Should().Be(before);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task AnOperatorEditedCommandSurvivesTheSeedBeingAppliedAgainAsync()
    {
        await using var connection = new NpgsqlConnection(fx.ConnectionString);
        await TransientStep.OpenAsync(connection);
        await using var transaction = await connection.BeginTransactionAsync();

        var registry = library.Registries[0];
        const string file = SeededVisualisationSource.ProvisionSeed;
        var datasource = registry.Datasources[0];

        await using (var edit = new NpgsqlCommand(
                         "update \"VisualisationRegistryDatasource\" set \"Command\" = \"Command\" || ' ' where \"Name\" = @n and \"VisualisationRegistryId\" in (select \"Id\" from \"VisualisationRegistry\" where \"Name\" = @r)",
                         connection))
        {
            edit.Parameters.AddWithValue("n", datasource.Name);
            edit.Parameters.AddWithValue("r", datasource.RegistryName);
            await edit.ExecuteNonQueryAsync();
        }

        var edited = await TextAsync(connection,
            $"select md5(\"Command\") from \"VisualisationRegistryDatasource\" where \"Name\" = '{datasource.Name.Replace("'", "''")}' and \"VisualisationRegistryId\" in (select \"Id\" from \"VisualisationRegistry\" where \"Name\" = '{datasource.RegistryName.Replace("'", "''")}')");

        await using (var command =
                     new NpgsqlCommand(SeedScript.ComposeProvisioningDefaultVisualisations(SeedScript.Read(file)),
                         connection))
        {
            command.CommandTimeout = 600;
            await command.ExecuteNonQueryAsync();
        }

        var after = await TextAsync(connection,
            $"select md5(\"Command\") from \"VisualisationRegistryDatasource\" where \"Name\" = '{datasource.Name.Replace("'", "''")}' and \"VisualisationRegistryId\" in (select \"Id\" from \"VisualisationRegistry\" where \"Name\" = '{datasource.RegistryName.Replace("'", "''")}')");

        after.Should().Be(edited);

        await transaction.RollbackAsync();
    }
}