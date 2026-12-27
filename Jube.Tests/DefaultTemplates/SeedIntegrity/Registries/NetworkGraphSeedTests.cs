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
public sealed class NetworkGraphSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void PatternKindLiteralsAreDefinedMembersAndEveryTileIsOrdered()
    {
        var defined = Enum.GetValues<Dto.Options.GraphPatternKind>().Select(v => (int)v).ToHashSet();
        var registry = library.Registry("Network: Graph");
        var offenders = new List<string>();

        foreach (var d in registry.Datasources)
        {
            foreach (Match m in Regex.Matches(d.Command, """
                                                         "KindId"\s*=\s*(\d+)
                                                         """).Where(match => !defined.Contains(int.Parse(match.Groups[1].Value)) &&
                                                                d.Name.Contains("Pattern", StringComparison.Ordinal)))
            {
                offenders.Add(d.Display + " kind " + m.Groups[1].Value);
            }

            if (!SqlAnalysis.Outer(d.Command).HasOrderBy)
            {
                offenders.Add(d.Display + " unordered");
            }
        }

        offenders.Should().BeEmpty();
        registry.Parameters.Should().BeEmpty();
    }
}