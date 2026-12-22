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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultVisualisationTemplateTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string FixtureKeys = "ZzTestFx%";

        private static readonly SeededLibrary library = SeededVisualisationSource.Load();

        private DbContext? db;

        public Task InitializeAsync()
        {
            db = fx.GetDbContext();

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            if (db != null)
            {
                await db.DisposeAsync();
            }
        }

        [Fact]
        public async Task TheMigratedDatabaseHoldsExactlyTheShippedLibraryAsTemplatesAsync()
        {
            var registries = await db!.DefaultVisualisationRegistry
                .Where(w => w.Deleted == 0 && !Sql.Like(w.Key, FixtureKeys)).ToListAsync();
            var parameters = await db.DefaultVisualisationRegistryParameter
                .Where(w => w.Deleted == 0 && !Sql.Like(w.Key, FixtureKeys)).ToListAsync();
            var datasources = await db.DefaultVisualisationRegistryDatasource
                .Where(w => w.Deleted == 0 && !Sql.Like(w.Key, FixtureKeys)).ToListAsync();

            registries.Should().HaveCount(24);
            parameters.Should().HaveCount(51);
            datasources.Should().HaveCount(201);

            library.Registries.Should().HaveCount(registries.Count);
            library.Parameters.Should().HaveCount(parameters.Count);
            library.Datasources.Should().HaveCount(datasources.Count);
        }

        [Fact]
        public async Task EveryTemplateRowOfTheDatabaseEqualsTheRowOfTheTemplateSeedAsync()
        {
            var registries = (await db!.DefaultVisualisationRegistry.ToListAsync()).ToDictionary(r => r.Key);
            var parameters = (await db.DefaultVisualisationRegistryParameter.ToListAsync()).ToDictionary(r => r.Key);
            var datasources = (await db.DefaultVisualisationRegistryDatasource.ToListAsync()).ToDictionary(r => r.Key);
            var offenders = new List<string>();

            foreach (var r in library.Registries)
            {
                if (!registries.TryGetValue(r.Key, out var row) || row.Guid != r.Guid || row.Name != r.Name ||
                    row.Description != r.Description || row.Columns != r.Columns || row.ColumnWidth != r.ColumnWidth ||
                    row.RowHeight != r.RowHeight || row.ContextKindId != r.ContextKindId ||
                    row.SortOrder != r.SortOrder ||
                    row.CreatedUser != "Administrator" || row.Deleted != 0)
                {
                    offenders.Add("registry " + r.Key);
                }

                foreach (var p in r.Parameters)
                {
                    if (!parameters.TryGetValue(p.Key, out var pr) || pr.Guid != p.Guid || pr.Name != p.Name ||
                        pr.Description != p.Description || pr.DataTypeId != p.DataTypeId ||
                        pr.DefaultValue != p.DefaultValue || pr.Required != p.Required ||
                        pr.DefaultVisualisationRegistryId != row?.Id)
                    {
                        offenders.Add("parameter " + p.Key);
                    }
                }

                foreach (var d in r.Datasources)
                {
                    if (!datasources.TryGetValue(d.Key, out var dr) || dr.Guid != d.Guid || dr.Name != d.Name ||
                        dr.Description != d.Description ||
                        !string.Equals(dr.Command, d.Command, StringComparison.Ordinal) ||
                        dr.Priority != d.Priority || dr.IncludeGrid != d.IncludeGrid || dr.ColumnSpan != d.ColumnSpan ||
                        dr.RowSpan != d.RowSpan || dr.ColumnStart != d.ColumnStart || dr.RowStart != d.RowStart ||
                        dr.DisplayKindId != d.DisplayKindId ||
                        !string.Equals(dr.TemplateText, d.TemplateText, StringComparison.Ordinal) ||
                        dr.DefaultVisualisationRegistryId != row?.Id)
                    {
                        offenders.Add("datasource " + d.Key);
                        continue;
                    }

                    var series = (await db.DefaultVisualisationRegistryDatasourceSeries
                            .Where(w => w.DefaultVisualisationRegistryDatasourceId == dr.Id && w.Deleted == 0)
                            .OrderBy(o => o.Ordinal).ToListAsync())
                        .Select(s => (s.Name, s.DataTypeId, s.Ordinal, s.RoleId, s.RoleOrder)).ToList();

                    if (!series.SequenceEqual(d.Series.OrderBy(s => s.Ordinal)
                            .Select(s => (s.Name, s.DataTypeId, s.Ordinal, s.RoleId, s.RoleOrder))))
                    {
                        offenders.Add("series of " + d.Key);
                    }
                }
            }

            offenders.Should().BeEmpty();
        }

        [Fact]
        public async Task TheTemplateSeedIsGuardedAgainstRunningTwiceAsync()
        {
            var text = SeedScript.Read(SeededVisualisationSource.TemplateSeed);

            text.Should().Contain("IF EXISTS (SELECT 1 FROM \"DefaultVisualisationRegistry\") THEN");

            var before = await db!.DefaultVisualisationRegistry.CountAsync();

            await using (var connection = new NpgsqlConnection(fx.ConnectionString))
            {
                await TransientStep.OpenAsync(connection);
                await using var command = new NpgsqlCommand(text, connection);
                command.CommandTimeout = 600;
                await command.ExecuteNonQueryAsync();
            }

            (await db.DefaultVisualisationRegistry.CountAsync()).Should().Be(before);
        }
    }
}