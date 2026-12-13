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

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class CasesAnalystActivitySeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void EveryCaseEventTypeLiteralIsWithinTheDefinedRangeAndDecodesToOneLabelEverywhere()
    {
        var labels = new Dictionary<int, HashSet<string>>();
        var offenders = new List<string>();

        foreach (var d in library.Datasources.Where(d =>
                     d.Command.Contains("CaseEventTypeId", StringComparison.Ordinal)))
        {
            foreach (Match m in Regex.Matches(d.Command, """
                                                         "CaseEventTypeId"\s*(?:=|IN)\s*\(?([0-9, ]+)\)?
                                                         """))
            {
                offenders.AddRange(m.Groups[1].Value
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(int.Parse).Where(i => i is < 1 or > 35).Select(i => d.Display + " id " + i));
            }

            foreach (Match m in Regex.Matches(d.Command,
                         """CASE [a-z]\."CaseEventTypeId"((?:\s+WHEN \d+ THEN '[^']*'){3,})"""))
            {
                foreach (Match w in Regex.Matches(m.Groups[1].Value, @"WHEN (\d+) THEN '([^']*)'"))
                {
                    var id = int.Parse(w.Groups[1].Value);

                    if (!labels.TryGetValue(id, out var set))
                    {
                        labels[id] = set = [];
                    }

                    set.Add(w.Groups[2].Value);
                }
            }
        }

        offenders.AddRange(labels.Where(l => l.Value.Count > 1)
            .Select(l => "id " + l.Key + " decodes as " + string.Join(" / ", l.Value)));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void ClosuresByAnalystByWeekAndCurrentLocksTakeNoWindowByDesign()
    {
        foreach (var name in new[] { "Closures by analyst by week", "Current locks" })
        {
            SqlAnalysis.Parameters(library.Datasource("Cases: Analyst Activity", name).Command).Should().BeEmpty(name);
        }
    }
}