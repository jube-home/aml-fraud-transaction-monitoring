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
public sealed class CasesSuppressionsSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void SuppressionStateLiteralsAreDefinedMembersOfTheStateEnumeration()
    {
        var defined = Enum.GetValues<Dto.Options.CaseSuppressionState>().Select(v => (int)v).ToHashSet();
        var offenders = new List<string>();

        foreach (var d in library.Registry("Cases: Suppressions and Overrides").Datasources)
        {
            foreach (Match m in Regex.Matches(d.Command, """
                                                         "StateId"\s*(?:=|IN)\s*\(?([0-9, ]+)\)?
                                                         """))
            {
                offenders.AddRange(m.Groups[1].Value
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(int.Parse).Where(i => !defined.Contains(i)).Select(i => d.Display + " state " + i));
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void SuppressionsExpiringInThirtyDaysUseUtcNowAndAClosedInterval()
    {
        var command = library.Datasource("Cases: Suppressions and Overrides", "Suppressions expiring in 30 days")
            .Command;

        command.Should().Contain("\"ExpiryDate\" >= (now() at time zone 'utc')")
            .And.Contain("\"ExpiryDate\" <= (now() at time zone 'utc') + interval '30 days'");
    }
}