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
using Jube.Data.Reporting;
using Jube.Service.DynamicSql;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationAccessTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static readonly string[] globalByDesign =
    [
    ];

    private static IEnumerable<string> Tables(SeededRegistry registry)
    {
        return registry.Datasources
            .SelectMany(d =>
                PostgresSqlValidator.CollectTableReferences(SqlAnalysis.PositionalForm(d.Command)).Distinct())
            .Distinct();
    }

    private static string Describe(SeededRegistry registry)
    {
        var permissions = Tables(registry).SelectMany(DynamicSqlTableAccess.RequiredPermissionsFor).Distinct()
            .OrderBy(p => p);

        return string.Join(",", permissions);
    }

    [Fact]
    public void ThePermissionsEachDefaultDashboardNeedsArePinnedPerRegistry()
    {
        var actual = library.Registries.OrderBy(r => r.Name, StringComparer.Ordinal)
            .ToDictionary(r => r.Name, Describe);

        actual.Should().Equal(PinnedPermissions.ByRegistry);
    }

    [Fact]
    public void EveryTableTheLibraryReadsHasATenantRowSecurityTemplateOrIsPinnedAsGlobal()
    {
        var tenantScoped = DynamicSqlTableAccess.BuildTenantAllowedTables(1);

        var tables = library.Registries.SelectMany(Tables).Distinct();

        tables.Where(t => !tenantScoped.ContainsKey(t) && !globalByDesign.Contains(t, StringComparer.OrdinalIgnoreCase))
            .Should().BeEmpty();
    }
}