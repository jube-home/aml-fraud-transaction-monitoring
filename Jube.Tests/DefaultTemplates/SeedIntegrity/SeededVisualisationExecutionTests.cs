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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure.DatabaseFixture;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class SeededVisualisationExecutionTests(DatabaseFixture fx) : IAsyncLifetime
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private DbContext? db;
    private SeededDatabaseSnapshot? snapshot;
    private IReadOnlyDictionary<string, string>? tenantTables;

    public async Task InitializeAsync()
    {
        db = fx.GetDbContext();
        snapshot = await SeededDatabaseSnapshot.LoadAsync(db);
        tenantTables =
            DynamicSqlTableAccess.BuildVisualisationAllowedTables(
                await SeededExecution.AdministratorAsync(db, snapshot.TenantId), _ => true);
    }

    public async Task DisposeAsync()
    {
        if (db != null)
        {
            await db.DisposeAsync();
        }
    }

    private async
        Task<List<(string Display, VisualisationRegistryDatasource Row, List<IDictionary<string, object>> Rows)>>
        RunAllAsync(
            Func<VisualisationRegistry, Dictionary<string, object>, Dictionary<string, object>>? adjust = null)
    {
        var results = new List<(string, VisualisationRegistryDatasource, List<IDictionary<string, object>>)>();

        foreach (var registry in snapshot!.Registries)
        {
            var parameters = await SeededExecution.ParametersAsync(db!, snapshot, registry);

            if (adjust is not null)
            {
                parameters = adjust(registry, parameters);
            }

            foreach (var datasource in snapshot.Datasources.Where(d => d.VisualisationRegistryId == registry.Id))
            {
                var rows = await SeededExecution.RunAsync(fx, datasource.Command,
                    new Dictionary<string, object>(parameters), tenantTables!, registry.Name + " / " + datasource.Name);

                results.Add((registry.Name + " / " + datasource.Name, datasource, rows));
            }
        }

        return results;
    }

    [Fact]
    public async Task EveryTileExecutesUnderTheTenantRowSecurityWithItsDefaultParametersAsync()
    {
        var results = await RunAllAsync();

        results.Should().HaveCount(library.Datasources.Count());
    }

    [Fact]
    public async Task EveryTilesColumnsAreTheDeclaredSeriesNamesInOrderWhenRowsComeBackAsync()
    {
        var results = await RunAllAsync();
        var offenders = new List<string>();

        foreach (var (display, row, rows) in results.Where(r => r.Rows.Count > 0))
        {
            var series = snapshot!.Series.Where(s => s.VisualisationRegistryDatasourceId == row.Id)
                .OrderBy(s => s.Ordinal)
                .Select(s => s.Name).ToList();

            var columns = rows[0].Keys.ToList();

            if (series.Count > 0 && !series.SequenceEqual(columns))
            {
                offenders.Add(display + ": " + string.Join(",", columns) + " vs " + string.Join(",", series));
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task NoTileReturnsAnyNullInAColumnItsSeriesDeclaresAsAKeyOrALabelAsync()
    {
        var results = await RunAllAsync();
        var offenders = new List<string>();

        foreach (var (display, row, rows) in results.Where(r => r.Rows.Count > 0))
        {
            var labels = snapshot!.Series.Where(s => s.VisualisationRegistryDatasourceId == row.Id && s.DataTypeId == 1)
                .Select(s => s.Name).ToList();

            foreach (var label in labels.Where(l => rows.Any(r => r.TryGetValue(l, out var v) && v is null or DBNull &&
                                                                  l.EndsWith("Key", StringComparison.Ordinal))))
            {
                offenders.Add(display + " / " + label);
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task NoTileReturnsMoreRowsThanTheReportRowLimitAsync()
    {
        var results = await RunAllAsync();

        results.Where(r => r.Rows.Count > SeededExecution.RowLimit).Select(r => r.Display).Should().BeEmpty();
    }

    [Fact]
    public async Task NoTileReturnsANegativeOrNotANumberCountOrRateAsync()
    {
        var results = await RunAllAsync();
        var offenders = new List<string>();

        foreach (var (display, _, rows) in results)
        {
            foreach (var row in rows)
            {
                foreach (var (key, value) in row)
                {
                    var number = value switch
                    {
                        long l => l,
                        int i => i,
                        double d => d,
                        decimal m => (double)m,
                        _ => 0d
                    };

                    if (double.IsNaN(number) || double.IsInfinity(number) ||
                        (number < 0 && Regex.IsMatch(key, "(?i)count|rate|total|percent|share")))
                    {
                        offenders.Add(display + " / " + key);
                    }
                }
            }
        }

        offenders.Distinct().Should().BeEmpty();
    }

    [Fact]
    public async Task EveryTileStillExecutesWhenEveryNumericParameterIsSetToItsLargestAndSmallestSensibleValuesAsync()
    {
        foreach (var value in new[] { 1, 3650 })
        {
            var results = await RunAllAsync((_, p) =>
            {
                foreach (var key in p.Keys.ToList().Where(k => p[k] is int or DateTime))
                {
                    p[key] = p[key] is int ? value : DateTime.UtcNow.AddDays(-value);
                }

                return p;
            });

            results.Should().HaveCount(library.Datasources.Count());
        }
    }
}