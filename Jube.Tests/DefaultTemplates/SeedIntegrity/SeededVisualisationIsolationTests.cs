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
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure.DatabaseFixture;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class SeededVisualisationIsolationTests(DatabaseFixture fx) : IAsyncLifetime
{
    private DbContext? db;
    private SeededDatabaseSnapshot? snapshot;

    public async Task InitializeAsync()
    {
        db = fx.GetDbContext();
        snapshot = await SeededDatabaseSnapshot.LoadAsync(db);
    }

    public async Task DisposeAsync()
    {
        if (db != null)
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task EveryTileExecutesForATenantThatHoldsNoDataAndListsReturnNoRowsKeyedToAnotherTenantAsync()
    {
        var allowed = DynamicSqlTableAccess.BuildVisualisationAllowedTables(fx.Seed.UserTenantB, _ => true);
        var offenders = new List<string>();

        foreach (var registry in snapshot!.Registries)
        {
            var parameters = await SeededExecution.ParametersAsync(db!, snapshot, registry);

            foreach (var datasource in snapshot.Datasources.Where(d => d.VisualisationRegistryId == registry.Id))
            {
                var rows = await SeededExecution.RunAsync(fx, datasource.Command,
                    new Dictionary<string, object>(parameters), allowed, registry.Name + " / " + datasource.Name);

                if (rows.Count > 0 && rows[0].Keys
                        .Any(k => k is "CaseKeyValue" or "EntryKeyValue" or "Case" or "Account" or "Key"))
                {
                    offenders.Add(registry.Name + " / " + datasource.Name + " " + rows.Count);
                }
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task TheSameTilesForTheTenantThatOwnsTheLibraryAreNotEmptyEverywhereSoTheIsolationTestHasTeethAsync()
    {
        var allowed =
            DynamicSqlTableAccess.BuildVisualisationAllowedTables(
                await SeededExecution.AdministratorAsync(db!, snapshot!.TenantId), _ => true);
        var seen = 0;

        foreach (var registry in snapshot.Registries)
        {
            var parameters = await SeededExecution.ParametersAsync(db!, snapshot, registry);

            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var datasource in snapshot.Datasources.Where(d => d.VisualisationRegistryId == registry.Id))
            {
                seen += (await SeededExecution.RunAsync(fx, datasource.Command,
                        new Dictionary<string, object>(parameters), allowed, registry.Name + " / " + datasource.Name))
                    .Count;
            }
        }

        seen.Should().BeGreaterThan(0);
    }
}