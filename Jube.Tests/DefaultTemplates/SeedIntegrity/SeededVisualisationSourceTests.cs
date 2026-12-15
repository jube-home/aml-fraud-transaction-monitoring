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
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using System.IO;
using Jube.Test.Security.PenTest;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationSourceTests
{
    private static readonly Dictionary<string, string> demonstrationsOutsideTheLibrary = new(StringComparer.Ordinal)
    {
        ["SeedDemonstrationVisualisationParameters"] =
            "seeded only on an unused database to show declaring a parameter, not a report of the library"
    };

    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void TheReaderSeesTheWholeLibraryAndLeavesNoStatementUnparsed()
    {
        library.Unparsed.Should().BeEmpty();
        library.Registries.Should().HaveCount(24);
        library.Datasources.Should().HaveCount(201);
        library.Parameters.Should().HaveCount(51);
        library.Series.Should().HaveCount(library.Datasources.Sum(d => d.Series.Count));
        library.Registries.Where(r => r.Datasources.Count == 0).Select(r => r.Name).Should().BeEmpty();
        library.Datasources.Where(d => d.Series.Count == 0).Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void TheDemonstrationSeedProvisionsTheTemplatesOnceAndNoLibrarySeedFileRemains()
    {
        var source = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Migrations", "Branches",
            "VueVapor", "SeedDemonstration.cs"));

        Regex.Matches(source,
                $"SeedScript\\.RunProvisioningDefaultVisualisations\\(this, \"{SeededVisualisationSource.ProvisionSeed}\"\\)")
            .Count.Should().Be(1);

        SeededVisualisationSource.AllSeedNames()
            .Where(n => !demonstrationsOutsideTheLibrary.ContainsKey(n))
            .Where(n => SeedScript.Read(n)
                .Contains("INSERT INTO \"VisualisationRegistry\" (", StringComparison.Ordinal))
            .Should().BeEmpty("the library is produced from the templates and no seed file holds a report of its own");
    }
}