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

using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class CaseWorkflowDashboardSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void EveryTileFiltersToTheOneCaseByIdAndTakesNoOtherParameter()
    {
        var registry = library.Registry("Case: Workflow Dashboard");

        registry.Parameters.Should().BeEmpty();

        registry.Datasources.Where(d => !SqlAnalysis.Parameters(d.Command).SequenceEqual(["Id"])).Select(d => d.Display)
            .Should().BeEmpty();

        registry.Datasources.Where(d => !Regex.IsMatch(d.Command,
            """\w+\."(Id|CaseKeyValue)"\s*=\s*@Id|\."Id"\s*=\s*@Id|= @Id""",
            RegexOptions.Singleline)).Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void NoTileReadsTheCasePayloadAndTheTileListIsPinned()
    {
        var registry = library.Registry("Case: Workflow Dashboard");

        registry.Datasources.Where(d => Regex.IsMatch(d.Command, """\bc\."Json"|CaseWorkflowXPath"""))
            .Select(d => d.Display)
            .Should().BeEmpty();

        registry.Datasources.Select(d => d.Name).Should().Equal("Case at a glance", "Service levels of the workflow",
            "Where the case is on the workflow", "Time in the status and what escalates it", "Queue position",
            "Rule that opened the case", "Transaction that opened the case", "What happened to the case", "Notes",
            "History of this key", "Other cases for this key", "Network signals for this key",
            "Suppressions on this case");
    }
}