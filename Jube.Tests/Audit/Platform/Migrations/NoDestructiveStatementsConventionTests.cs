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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class NoDestructiveStatementsConventionTests
    {
        private static readonly Dictionary<string, int> reviewed = new()
        {
            ["Helpers/AskJoobySchema.cs|delete from"] = 1,
            ["Helpers/ObservabilitySchema.cs|truncate"] = 1,
            ["Seeds/SeedCaseNarrativeDemonstration.sql|delete from"] = 2,
            ["Seeds/DefaultVisualisationTemplates.sql|truncate"] = 1,
            ["Seeds/SeedDemonstrationDocumentedConfiguration.sql|truncate"] = 1,
            ["Seeds/SeedDemonstrationExhaustive.sql|drop table"] = 4
        };

        [Fact]
        public void EveryDestructiveStatementUnderTheBranchMigrationsIsAReviewedOne()
        {
            var root = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.Migrations", "Branches", "VueVapor");

            var found = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".sql", StringComparison.Ordinal))
                .SelectMany(f => destructive.Matches(File.ReadAllText(f)).Select(m =>
                    $"{Path.GetRelativePath(root, f).Replace('\\', '/')}|{m.Value.ToLowerInvariant()}"))
                .GroupBy(g => g)
                .ToDictionary(g => g.Key, g => g.Count());

            found.Should().BeEquivalentTo(reviewed);
        }

        private static readonly Regex destructive =
            new("drop table|Delete\\.Table|truncate|delete from", RegexOptions.IgnoreCase);
    }
}