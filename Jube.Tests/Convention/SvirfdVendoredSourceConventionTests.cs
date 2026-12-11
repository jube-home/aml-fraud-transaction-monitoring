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
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Svirfd;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class SvirfdVendoredSourceConventionTests
    {
        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        [Fact]
        public void NoProjectReferencesTheSvirfdPackage()
        {
            var root = SolutionRoot();
            var offenders = Directory.EnumerateDirectories(root)
                .SelectMany(directory => Directory.EnumerateFiles(directory, "*.csproj"))
                .Where(project => Regex.IsMatch(File.ReadAllText(project),
                    "<(PackageReference|PackageVersion)\\s+Include=\"Svirfd[\".]", RegexOptions.IgnoreCase))
                .Select(project => Path.GetRelativePath(root, project));

            offenders.Should().BeEmpty();
        }

        [Fact]
        public void TheLibraryIsCompiledIntoTheSvirfdProjectUnderItsOwnProductVersion()
        {
            var assembly = typeof(SvirfdClient).Assembly;

            assembly.GetName().Name.Should().Be("Jube.Svirfd");
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().Required().InformationalVersion
                .Should().StartWith("0.0.3");
            assembly.GetManifestResourceNames().Should()
                .Contain(["Svirfd.DataCentres.csv", "Svirfd.TimeZones.csv", "Svirfd.DataCentreAsns.csv"]);
        }
    }
}
