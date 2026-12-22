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
public sealed class CasesRegistersSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static readonly string[] registers =
    [
        "Open case register", "Closed case register", "Diary entries due", "Payment holds in force",
        "Legal hold register", "Quality sample register"
    ];

    [Fact]
    public void EachRegisterOrdersByAUniqueKeyAsItsLastSortTerm()
    {
        var offenders = registers.Where(n =>
        {
            var command = library.Datasource("Cases: Registers", n).Command;
            var order = Regex.Match(command, @"ORDER BY(?<terms>.*?)(?:LIMIT \d+)?$",
                    RegexOptions.Singleline | RegexOptions.RightToLeft)
                .Groups["terms"].Value;

            return !Regex.IsMatch(order.Trim(), """
                                                "Id"(\s+(ASC|DESC))?\s*$
                                                """);
        }).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void TheOpenAndClosedRegistersAreMutuallyExclusiveByPredicate()
    {
        var open = library.Datasource("Cases: Registers", "Open case register").Command;
        var closed = library.Datasource("Cases: Registers", "Closed case register").Command;

        Regex.IsMatch(open, """
                            "ClosedStatusId"\s+IS DISTINCT FROM 3
                            """).Should().BeTrue();
        closed.Should().Contain("WHERE cs.closed AND");
        library.Registry("Cases: Registers").Commands
            .Count(c => c.Contains("IS NOT DISTINCT FROM 3", StringComparison.Ordinal)).Should().BeGreaterThan(0);
    }

    [Fact]
    public void DiaryEntriesDueIsComparedWithUtcNow()
    {
        library.Datasource("Cases: Registers", "Diary entries due").Command.Should()
            .Contain("now() at time zone 'utc'");
    }
}