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
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class ScreeningSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void ScreeningReadsHitsOnlyFromTheEngineSanctionSectionAndNeverFromAConfiguredSource()
    {
        var offenders = library.Registries.Where(r => r.Name.Contains("Screening", StringComparison.Ordinal))
            .SelectMany(r => r.Datasources.Where(d => Regex.IsMatch(d.Command, """
                                                                               "Json"|\.json\b
                                                                               """) &&
                                                      !Regex.IsMatch(d.Command, """(?:"Json"|\.json)->'sanction'""")))
            .Select(d => d.Display).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void TheListedEntriesAndRejectedRowsTilesAreTheSameSqlInBothScreeningRegistries()
    {
        foreach (var name in new[] { "Listed entries by source", "Rejected rows by reason" })
        {
            var executive = library.Datasource("Executive: Screening Overview", name);
            var screening = library.Datasource("Screening: Sanctions Lists", name);

            executive.Series.Select(x => (x.Name, x.DataTypeId)).Should()
                .Equal(screening.Series.Select(x => (x.Name, x.DataTypeId)));
            executive.DisplayKindId.Should().Be(screening.DisplayKindId);

            Regex.Matches(executive.Command, """
                                             (?:FROM|JOIN)\s+"(\w+)"
                                             """).Select(x => x.Groups[1].Value).OrderBy(x => x, StringComparer.Ordinal)
                .Should().Equal(Regex.Matches(screening.Command, """
                                                                 (?:FROM|JOIN)\s+"(\w+)"
                                                                 """).Select(x => x.Groups[1].Value)
                    .OrderBy(x => x, StringComparer.Ordinal));
        }
    }
}