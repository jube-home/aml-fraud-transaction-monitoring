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
using Jube.Dto.Options;
using Jube.Service.Charts.Datasource;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationMappingTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void EveryMappedSeriesBelongsToARoleOfItsKindAndHasADataTypeTheRoleAccepts()
    {
        var offenders = new List<string>();

        foreach (var d in library.Datasources.Where(d => d.DisplayKindId.HasValue &&
                                                         d.DisplayKindId != (int)DatasourceDisplayKind.Template))
        {
            var kind = DatasourceChartKinds.Get((DatasourceDisplayKind)d.DisplayKindId!.Value);

            foreach (var s in d.Series.Where(s => s.RoleId.HasValue))
            {
                var spec = kind.Roles.FirstOrDefault(r => (int)r.Role == s.RoleId);

                if (spec is null)
                {
                    offenders.Add(d.Display + " / " + s.Name + " role " + s.RoleId + " not used by " + kind.Name);
                }
                else if (!DatasourceChartMappingResolver.Accepts(spec.Accepts, (SeriesDataType)s.DataTypeId))
                {
                    offenders.Add(d.Display + " / " + s.Name + " type " + s.DataTypeId + " refused by " + spec.Role);
                }
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryChartedTileMapsEveryRoleItsKindRequires()
    {
        var offenders = library.Datasources.Where(d => d.DisplayKindId.HasValue &&
                                                       d.DisplayKindId != (int)DatasourceDisplayKind.Template)
            .SelectMany(d =>
            {
                var kind = DatasourceChartKinds.Get((DatasourceDisplayKind)d.DisplayKindId!.Value);
                var mapped = d.Series.Where(s => s.RoleId.HasValue).Select(s => s.RoleId!.Value).ToHashSet();

                return kind.Roles
                    .Where(r => r is { Optional: false, AutoAssign: false } && !mapped.Contains((int)r.Role))
                    .Select(spec => d.Display + " (" + kind.Name + ") lacks " + spec.Role);
            })
            .ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoColumnOfATileHoldsMoreThanOneName()
    {
        library.Datasources.Where(d =>
                d.Series.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void AtLeastOneTileHidesAGridColumnAndOnlyTilesThatShowAGridHideOne()
    {
        var hiding = library.Datasources.Where(d => d.Series.Any(s => s.GridHidden)).ToList();

        hiding.Should().NotBeEmpty("one seeded tile illustrates the In grid switch");
        hiding.Where(d => d.IncludeGrid != 1).Select(d => d.Display).Should().BeEmpty();
        hiding.Where(d => d.Series.All(s => s.GridHidden)).Select(d => d.Display).Should()
            .BeEmpty("a tile that shows a grid keeps at least one column in it");
    }
}