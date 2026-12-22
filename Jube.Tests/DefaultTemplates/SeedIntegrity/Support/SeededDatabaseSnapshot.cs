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
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal sealed class SeededDatabaseSnapshot
{
    private static readonly string[] prefixes =
    [
        "Executive: ", "Rules: ", "Monitoring: ", "Cases: ", "Screening: ", "Configuration: ", "Models: ", "Network: ",
        "Platform: ", "Case: "
    ];

    public required int TenantId { get; init; }
    public required Guid RoleGuid { get; init; }
    public required List<VisualisationRegistry> Registries { get; init; }
    public required List<VisualisationRegistryParameter> Parameters { get; init; }
    public required List<VisualisationRegistryDatasource> Datasources { get; init; }
    public required List<VisualisationRegistryDatasourceSeries> Series { get; init; }
    public required List<VisualisationRegistryRole> RegistryGrants { get; init; }

    public static async Task<SeededDatabaseSnapshot> LoadAsync(DbContext db)
    {
        var anchor = await db.GetTable<VisualisationRegistry>()
            .Where(r => r.Name == "Cases: Registers" && (r.Deleted == 0 || r.Deleted == null))
            .Select(r => r.TenantRegistryId).FirstOrDefaultAsync();

        var tenant = anchor ?? 0;

        var registries = (await db.GetTable<VisualisationRegistry>()
                .Where(r => r.TenantRegistryId == tenant && (r.Deleted == 0 || r.Deleted == null)).ToListAsync())
            .Where(r => prefixes.Any(p => r.Name.StartsWith(p, StringComparison.Ordinal))).ToList();

        var ids = registries.Select(r => r.Id).ToList();

        var datasources = await db.GetTable<VisualisationRegistryDatasource>()
            .Where(d => ids.Contains(d.VisualisationRegistryId ?? 0) && (d.Deleted == 0 || d.Deleted == null))
            .ToListAsync();

        var dsIds = datasources.Select(d => d.Id).ToList();

        var role = await db.GetTable<RoleRegistry>()
            .Where(r => r.TenantRegistryId == tenant && r.Name == "Administrator" &&
                        (r.Deleted == 0 || r.Deleted == null))
            .OrderBy(r => r.Id).Select(r => r.Guid).FirstOrDefaultAsync();

        return new SeededDatabaseSnapshot
        {
            TenantId = tenant,
            RoleGuid = role,
            Registries = registries,
            Datasources = datasources,
            Parameters = await db.GetTable<VisualisationRegistryParameter>()
                .Where(p => ids.Contains(p.VisualisationRegistryId ?? 0) && (p.Deleted == 0 || p.Deleted == null))
                .ToListAsync(),
            Series = await db.GetTable<VisualisationRegistryDatasourceSeries>()
                .Where(s => dsIds.Contains(s.VisualisationRegistryDatasourceId ?? 0) && s.Deleted == 0).ToListAsync(),
            RegistryGrants = await db.GetTable<VisualisationRegistryRole>()
                .Where(g => g.Deleted == 0 || g.Deleted == null).ToListAsync()
        };
    }
}