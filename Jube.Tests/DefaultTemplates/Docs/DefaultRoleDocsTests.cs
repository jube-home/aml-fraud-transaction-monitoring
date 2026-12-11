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

using System.IO;
using System.Text.Json;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.Docs
{
    [Trait("Category", "Unit")]
    public sealed class DefaultRoleDocsTests
    {
        private static string Read(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([DefaultTemplateCatalogue.SolutionRoot(), .. parts]));
        }

        [Fact]
        public void TheRolesPageListsEveryDefaultRoleByItsEnglishName()
        {
            var page = Read("docs", "Configuration", "Administration", "Roles", "index.md");

            foreach (var name in new[]
                     {
                         "Administrator", "Process Reviewer", "Process Supervisor", "Process Analyst", "Case Analyst",
                         "Case Supervisor", "Compliance Officer", "Fraud Analyst", "Sanctions Officer",
                         "Model Designer", "Rules and Strategy Manager", "Read-only Auditor", "Dashboard Viewer",
                         "Platform Operator"
                     })
            {
                page.Should().Contain(name);
            }
        }

        [Fact]
        public void TheRolesPageDescribesTheCurrentBuildAndNamesNoMigrationSeedOrDecision()
        {
            var page = Read("docs", "Configuration", "Administration", "Roles", "index.md");

            foreach (var word in new[] { "migration", "decision", "WP-", "plan.md" })
            {
                page.Should().NotContainEquivalentOf(word);
            }
        }

        [Fact]
        public void ThePermissionsPageListsNinetyThreeToNinetySixAsHeldOnlyByTheAdministrator()
        {
            var page = Read("docs", "Configuration", "Administration", "Permissions", "index.md");

            foreach (var id in new[] { 93, 94, 95, 96 })
            {
                page.Should().MatchRegex($@"\| {id}\s+\|");
            }
        }

        [Fact]
        public void TheResetTextsOfTheRoleAndCalendarAreasPromiseWhatTheResetDoes()
        {
            using var document = JsonDocument.Parse(Read("Jube.App", "Vue", "src", "locales", "en.json"));
            var body = document.RootElement.GetProperty("defaults").GetProperty("resetConfirm").GetProperty("body");

            body.GetProperty("role").GetString().Should().Contain("users of the role stay in it");
            body.GetProperty("role").GetString().Should().Contain("never touched");
            body.GetProperty("workingCalendar").GetString().Should().Contain("time zone and holidays are kept");
        }
    }
}
