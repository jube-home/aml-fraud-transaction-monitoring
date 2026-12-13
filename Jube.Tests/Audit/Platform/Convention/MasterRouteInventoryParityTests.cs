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

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Audit.Platform.Convention
{
    [Trait("Category", "Unit")]
    public sealed class MasterRouteInventoryParityTests
    {
        private static readonly Regex mapping = new("""
                                                    \.Map(Get|Post|Put|Delete|Patch)\(\s*"([^"]*)"
                                                    """,
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly (string File, string Verb, string Route)[] replacedOrRetired =
        [
            ("CaseFileEndpoints", "POST", "Remove"),
            ("PreservationEndpoints", "GET", "ExportPeek"),
            ("VersionHistoryEndpointMapper", "GET", "Compare"),
            ("VisualisationRegistryDatasourceRoleEndpoints", "GET",
                "ByVisualisationRegistryDatasourceGuid/{guid:guid}"),
            ("VisualisationRegistryParameterRoleEndpoints", "GET", "ByVisualisationRegistryParameterGuid/{guid:guid}")
        ];

        private static (string Verb, string Route)[] BranchRoutes()
        {
            var directory = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Endpoints");

            return
            [
                .. Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
                    .SelectMany(file => mapping.Matches(File.ReadAllText(file)))
                    .Select(m => (m.Groups[1].Value.ToUpperInvariant(), m.Groups[2].Value.ToLowerInvariant()))
                    .Distinct()
            ];
        }

        [Fact]
        public void EveryRouteMasterMappedIsStillMappedByAnEndpointFileExceptTheNamedRetiredOnes()
        {
            var branch = BranchRoutes().ToHashSet();

            var missing = MasterRoutes.All
                .Where(r => !branch.Contains((r.Verb, r.Route.ToLowerInvariant())))
                .Select(r => (r.File, r.Verb, r.Route))
                .ToList();

            missing.Should().BeEquivalentTo(replacedOrRetired);
        }
    }
}