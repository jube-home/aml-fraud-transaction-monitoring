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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class AskJoobySettingDirectReadConventionTests
    {
        private static readonly string[] excludedProjects =
            ["Jube.Tests", "Jube.Migrations", "Jube.LoadTest", "Jube.Cluster", "Jube.Helm", "Jube.DynamicEnvironment"];

        private static readonly Regex directRead = new(
            "AppSettings\\(\\s*\"(?:Enable)?AskJooby",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static IEnumerable<string> Sources()
        {
            var separator = Path.DirectorySeparatorChar;

            return Directory.EnumerateDirectories(SolutionRoot(), "Jube.*")
                .Where(d => !excludedProjects.Contains(Path.GetFileName(d)))
                .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
                .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}"));
        }

        [Fact]
        public void NoCodeReadsAnAskJoobySettingDirectlyFromTheEnvironmentOutsideTheResolver()
        {
            var offenders = Sources()
                .Where(path => directRead.IsMatch(File.ReadAllText(path)))
                .Select(path => Path.GetRelativePath(SolutionRoot(), path).Replace('\\', '/'))
                .ToList();

            offenders.Should().BeEmpty(
                "Ask Jooby settings are read through IAskJoobySettings, or AskJoobyStartupSettings for the values read once at start up, so that an administrator sees and can change every one of them");
        }

        [Fact]
        public void TheScanIsLookingAtRealSources()
        {
            Sources().Count().Should().BeGreaterThan(500);
        }
    }
}
