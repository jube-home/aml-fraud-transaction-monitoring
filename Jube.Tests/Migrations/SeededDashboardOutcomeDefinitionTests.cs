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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public class SeededDashboardOutcomeDefinitionTests
    {
        [Fact]
        public void NoSeedScriptDecidesAnOutcomeFromAClosedReason()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "Jube.Migrations")))
            {
                directory = directory.Parent;
            }

            var files = Directory.GetFiles(
                Path.Combine(directory!.FullName, "Jube.Migrations", "Branches", "VueVapor", "Seeds"), "*.sql");
            var remaining = files
                .Where(file => Regex.IsMatch(File.ReadAllText(file),
                    "ClosedReasonId\" IN \\([0-9, ]+\\) OR st\\.\"OutcomeId\""))
                .Select(Path.GetFileName).ToList();

            files.Should().NotBeEmpty();
            remaining.Should().BeEmpty();
        }
    }
}