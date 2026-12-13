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
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class SeededVisualisationDatabaseTests(DatabaseFixture fx) : IAsyncLifetime
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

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
    public void TheMigratedDatabaseHoldsTheLibraryAndTheTestFailsWhenItDoesNot()
    {
        snapshot!.TenantId.Should().BeGreaterThan(0);
        snapshot.Registries.Should().HaveCount(library.Registries.Count);
        snapshot.Datasources.Should().HaveCount(library.Datasources.Count());
        snapshot.Parameters.Should().HaveCount(library.Parameters.Count());
    }

    [Fact]
    public void EveryRegistryParameterDatasourceSeriesAndGrantOfTheSourceExistsInTheDatabaseWithEqualValues()
    {
        var offenders = new List<string>();
        var s = snapshot!;

        foreach (var r in library.Registries)
        {
            var row = s.Registries.SingleOrDefault(x => x.Name == r.Name);

            if (row is null)
            {
                offenders.Add("registry missing " + r.Name);
                continue;
            }

            if (row.Columns != r.Columns || row.ColumnWidth != r.ColumnWidth || row.RowHeight != r.RowHeight ||
                row.ContextKindId != r.ContextKindId || row.DefaultTemplateGuid != r.Guid ||
                row.Description != r.Description ||
                row.Version != 1 || row.Active != 1 || row.Locked != 0 || row.CreatedUser != "Administrator")
            {
                offenders.Add("registry values " + r.Name);
            }

            if (s.RegistryGrants.Count(g =>
                    g.VisualisationRegistryGuid == row.Guid && g.RoleRegistryGuid == s.RoleGuid) != 1)
            {
                offenders.Add("registry grant " + r.Name);
            }

            offenders.AddRange(r.Parameters
                .Select(p => (Parameter: p,
                    Row: s.Parameters.SingleOrDefault(x => x.VisualisationRegistryId == row.Id && x.Name == p.Name)))
                .Where(w => w.Row is null || w.Row.DataTypeId != w.Parameter.DataTypeId ||
                            w.Row.DefaultValue != w.Parameter.DefaultValue ||
                            w.Row.Required != w.Parameter.Required ||
                            w.Row.Description != w.Parameter.Description || w.Row.Version != 1 ||
                            w.Row.Active != 1 || w.Row.Locked != 0)
                .Select(w => "parameter " + r.Name + " / " + w.Parameter.Name));

            foreach (var d in r.Datasources)
            {
                var dr = s.Datasources.SingleOrDefault(x => x.VisualisationRegistryId == row.Id && x.Name == d.Name);

                if (dr is null)
                {
                    offenders.Add("datasource missing " + d.Display);
                    continue;
                }

                // ReSharper disable once CompareOfFloatsByEqualityOperator
                if (!string.Equals(dr.Command, d.Command, StringComparison.Ordinal) || dr.Priority != d.Priority ||
                    dr.IncludeGrid != d.IncludeGrid || dr.ColumnSpan != d.ColumnSpan || dr.RowSpan != d.RowSpan ||
                    dr.DisplayKindId != d.DisplayKindId ||
                    !string.Equals(dr.TemplateText, d.TemplateText, StringComparison.Ordinal) ||
                    dr.Description != d.Description || dr.ColumnStart != d.ColumnStart || dr.RowStart != d.RowStart ||
                    dr.Version != 1 || dr.Active != 1 || dr.Locked != 0)
                {
                    offenders.Add("datasource values " + d.Display);
                }

                var series = s.Series.Where(x => x.VisualisationRegistryDatasourceId == dr.Id).OrderBy(x => x.Ordinal)
                    .Select(x => (x.Name, x.DataTypeId, x.Ordinal, x.RoleId, x.RoleOrder)).ToList();

                if (!series.SequenceEqual(d.Series.OrderBy(x => x.Ordinal)
                        .Select(x => (x.Name, x.DataTypeId, x.Ordinal, x.RoleId, x.RoleOrder))))
                {
                    offenders.Add("series " + d.Display);
                }
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task NoLiveRowOfTheLibraryTenantLacksAParentAndEveryRoleRowHasALiveParentAndRoleAsync()
    {
        var s = snapshot!;
        var offenders = new List<string>();
        var registryIds = s.Registries.Select(r => r.Id).ToHashSet();
        var datasourceIds = s.Datasources.Select(d => d.Id).ToHashSet();

        offenders.AddRange(s.Datasources.Where(d => !registryIds.Contains(d.VisualisationRegistryId ?? 0))
            .Select(d => "datasource " + d.Name));
        offenders.AddRange(s.Parameters.Where(p => !registryIds.Contains(p.VisualisationRegistryId ?? 0))
            .Select(p => "parameter " + p.Name));
        offenders.AddRange(s.Series.Where(x => !datasourceIds.Contains(x.VisualisationRegistryDatasourceId ?? 0))
            .Select(x => "series " + x.Name));

        var roles = (await db!.GetTable<RoleRegistry>()
            .Where(r => r.TenantRegistryId == s.TenantId && (r.Deleted == 0 || r.Deleted == null))
            .Select(r => r.Guid).ToListAsync()).ToHashSet();

        var registryGuids = s.Registries.Select(r => r.Guid).ToHashSet();

        offenders.AddRange(s.RegistryGrants
            .Where(g => registryGuids.Contains(g.VisualisationRegistryGuid) && !roles.Contains(g.RoleRegistryGuid))
            .Select(g => "registry grant role " + g.Guid));

        var liveRegistryGuids = (await db!.GetTable<VisualisationRegistry>()
            .Where(r => r.Deleted == 0 || r.Deleted == null).Select(r => r.Guid).ToListAsync()).ToHashSet();

        offenders.AddRange(s.RegistryGrants.Where(g => !liveRegistryGuids.Contains(g.VisualisationRegistryGuid))
            .Select(g => "orphan registry grant " + g.VisualisationRegistryGuid));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task NoGuidAppearsTwiceInTheRegistryDatasourceAndParameterTablesIncludingLogicallyDeletedRowsAsync()
    {
        var registries = await db!.GetTable<VisualisationRegistry>().Where(r => !r.Name.StartsWith("ZzTest"))
            .Select(r => r.Guid).ToListAsync();
        var datasources = await db!.GetTable<VisualisationRegistryDatasource>().Select(r => r.Guid).ToListAsync();
        var parameters = await db!.GetTable<VisualisationRegistryParameter>().Select(r => r.Guid).ToListAsync();

        registries.GroupBy(g => g).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();
        datasources.GroupBy(g => g).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();
        parameters.GroupBy(g => g).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();
    }

    [Fact]
    public async Task TheProvisionSeedRecordedItselfAsAnAppliedUnitAndAlteredNothingItDoesNotOwnAsync()
    {
        var units = await db!.GetTable<SeedProvenance>().Where(p => p.TableName == "SeedUnit" && p.Deleted == 0)
            .ToListAsync();
        var offenders = new List<string>();
        var key = SeedAnchors.Key(SeededVisualisationSource.ProvisionSeed);
        var unit = units.Where(u => u.SeedKey == key).ToList();

        if (unit.Count != 1 || unit[0].TargetId is not (1 or 2))
        {
            offenders.Add("units " + unit.Count + " target " + unit.FirstOrDefault()?.TargetId);
        }

        if (units.Any(u => u.SeedKey.StartsWith(key + ":", StringComparison.Ordinal)))
        {
            offenders.Add("altered-unowned");
        }

        var recorded = (await db!.GetTable<SeedProvenance>()
            .Where(p => p.TableName == "VisualisationRegistry" && p.Deleted == 0)
            .Select(p => p.RowGuid).ToListAsync()).ToHashSet();

        offenders.AddRange(snapshot!.Registries.Where(r => !recorded.Contains(r.Guid))
            .Select(r => "no provenance " + r.Name));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public async Task TheDemonstrationTenantHoldsTheLatchAndOneCopyOfEveryTemplateEachMarkedWithItsTemplateGuidAsync()
    {
        var latch = await db!.GetTable<DefaultProvision>()
            .Where(l => l.TenantRegistryId == snapshot!.TenantId && l.DefaultAreaId == 1 && l.Deleted == 0)
            .ToListAsync();

        latch.Should().ContainSingle();
        latch[0].Generation.Should().Be(0);
        latch[0].ProvisionedUser.Should().Be("Administrator");
        latch[0].ResetDate.Should().BeNull();

        var marked = snapshot!.Registries.Where(r => r.DefaultTemplateGuid != null)
            .Select(r => r.DefaultTemplateGuid!.Value)
            .ToList();

        marked.Should().BeEquivalentTo(library.Registries.Select(r => r.Guid));

        var templates = await db!.GetTable<DefaultVisualisationRegistry>().Where(t => t.Deleted == 0).CountAsync();

        templates.Should().BeGreaterThanOrEqualTo(library.Registries.Count);
    }

    [Fact]
    public async Task
        TheExampleWorkflowPointsAtTheLiveCaseWorkflowDashboardOfTheSameTenantWithVisualisationEnabledAsync()
    {
        var example = await db!.GetTable<CaseWorkflow>()
            .SingleAsync(w =>
                w.Name == "Detailed Account Financial Transactions Cases" && (w.Deleted == 0 || w.Deleted == null));

        var dashboard = await db!.GetTable<VisualisationRegistry>()
            .SingleAsync(r => r.Guid == example.VisualisationRegistryGuid);

        example.EnableVisualisation.Should().Be(1);
        dashboard.Name.Should().Be("Case: Workflow Dashboard");
        dashboard.TenantRegistryId.Should().Be(snapshot!.TenantId);
        (dashboard.Deleted ?? 0).Should().Be(0);
    }

    [Fact]
    public void EveryRegistryIsGrantedToTheAdministratorRoleOfTheSeedTenantResolvedAtTestTime()
    {
        var s = snapshot!;

        s.RoleGuid.Should().NotBe(Guid.Empty);

        s.Registries.Where(r =>
                !s.RegistryGrants.Any(g => g.VisualisationRegistryGuid == r.Guid && g.RoleRegistryGuid == s.RoleGuid))
            .Select(r => r.Name).Should().BeEmpty();
    }
}