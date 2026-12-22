/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DefaultTemplates.Docs
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProvisionDocsTests
    {
        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([DefaultTemplateCatalogue.SolutionRoot(), .. parts]));
        }

        private static string DefaultReportsPage()
        {
            return Read("docs", "Configuration", "Visualisations", "DefaultReports", "index.md");
        }

        private static string EnglishDefault(params string[] path)
        {
            using var document = JsonDocument.Parse(Read("Jube.App", "Vue", "src", "locales", "en.json"));

            var node = document.RootElement.GetProperty("defaults");

            node = path.Aggregate(node, (current, part) => current.GetProperty(part));

            return node.GetString()!;
        }

        [Fact]
        public void TheDefaultReportsPageStatesWhatProvisioningAndResetDoAndWhoMayDoThem()
        {
            var page = DefaultReportsPage();

            page.Should().Contain("once for a tenant");
            page.Should().Contain("permission 93");
            page.Should().Contain("Unchanged since it was provisioned");
            page.Should().Contain("kept");
            page.Should().Contain("Never touched");
            page.Should().Contain("Deleted by a person");
            page.Should().Contain("Reading a default report is a separate matter");
        }

        [Fact]
        public void TheDefaultReportsPageDescribesTheCurrentBuildAndNamesNoMigrationSeedOrDecision()
        {
            var page = DefaultReportsPage();

            foreach (var word in new[] { "migration", "seed", "decision", "WP-", "plan.md" })
            {
                page.Should().NotContainEquivalentOf(word);
            }
        }

        [Fact]
        public void TheButtonLabelsAndDialogWordsQuotedInTheDocsAreTheEnglishLocaleValues()
        {
            var page = DefaultReportsPage();

            page.Should().Contain($"**{EnglishDefault("provision", "visualisation")}**");
            page.Should().Contain($"**{EnglishDefault("reset", "visualisation")}**");
            page.Should().Contain($"**{EnglishDefault("reset", "confirm")}**");
            page.Should().Contain($"**{EnglishDefault("cancel")}**");
            page.Should().Contain(EnglishDefault("resetConfirm", "body", "visualisation").Split(". ")[^1].TrimEnd('.')
                .ToLowerInvariant());
        }

        [Fact]
        public void ThePermissionTableListsNinetyThreeToNinetySixWithTheNamesTheMigrationSeeds()
        {
            var page = MarkdownText.Unpadded(DefaultReportsPage());
            var source = Read("Jube.Migrations", "Branches", "VueVapor", "Helpers", "PermissionData.cs");

            foreach (var id in new[] { 93, 94, 95, 96 })
            {
                var seeded = Regex.Match(source, $"""\(\s*{id},\s*"(?<name>[^"]+)"\)""");

                seeded.Success.Should().BeTrue();
                page.Should().Contain($"| {id} | {seeded.Groups["name"].Value} |");
            }
        }

        [Fact]
        public void
            TheReportLibraryAndExecutiveDashboardsPagesNoLongerClaimToBeInstalledAndLinkToTheDefaultReportsPage()
        {
            foreach (var folder in new[] { "ReportLibrary", "ExecutiveDashboards" })
            {
                var page = Read("docs", "Configuration", "Visualisations", folder, "index.md");

                page.Should().Contain("../DefaultReports/index.html");
                page.Should().NotContainEquivalentOf("examples only");
                page.Should().NotContainEquivalentOf("are installed");
                page.Should().NotContainEquivalentOf("is installed");
            }
        }

        [Fact]
        public void TheManualTestingGuideHasAStepForProvisioningAndResettingTheDefaultReports()
        {
            var guide = Read("docs", "Developers", "Testing", "ManualTestingGuide.md");
            var row = guide.Split('\n')
                .FirstOrDefault(line => line.Contains("Provision default reports", StringComparison.Ordinal));

            row.Should().NotBeNull();
            row.Should().Contain("DefaultReports/index.md");
            guide.Should().Contain("**Reset default reports**");
        }
    }
}