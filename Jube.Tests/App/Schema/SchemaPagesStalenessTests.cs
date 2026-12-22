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
using Jube.Schema.Constitution;
using Jube.Schema.Rendering;
using Jube.Schema.Writing;
using Xunit;

namespace Jube.Test.App.Schema
{
    [Trait("Category", "Unit")]
    public sealed class SchemaPagesStalenessTests
    {
        [Fact]
        public void TheSchemaPagesCommittedWithTheTreeAreExactlyWhatTheMappedClassesConstituteNow()
        {
            var root = Security.PenTest.PenTestPaths.RepositoryRoot;
            var joined = SchemaConstitution.Join(typeof(Data.Poco.TenantRegistry).Assembly);
            var pages = SchemaPageBuilder.Build(joined);

            var stale = SchemaPageWriter.Stale(root, pages);

            stale.Should().BeEmpty(
                $"{stale.Count} schema pages differ from what the mapped classes constitute " +
                $"({string.Join(", ", stale.Take(8))}{(stale.Count > 8 ? ", ..." : string.Empty)}). " +
                "Build Jube.App, or run it with --schema-constitute <repository root>, and commit the pages.");
        }

        [Fact]
        public void TheTitlesTheNavigationParentsAreResolvedByAreUniqueAcrossTheWholeDocumentation()
        {
            var docs = Path.Combine(Security.PenTest.PenTestPaths.RepositoryRoot, "docs");
            var titles = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var file in Directory.EnumerateFiles(docs, "*.md", SearchOption.AllDirectories))
            {
                var match = Regex.Match(File.ReadAllText(file),
                    @"\A---\r?\n(?:.*\r?\n)*?title: (?<title>[^\r\n]+)\r?\n",
                    RegexOptions.None, TimeSpan.FromSeconds(5));

                if (!match.Success)
                {
                    continue;
                }

                var title = match.Groups["title"].Value.Trim().Trim('"');

                if (!titles.TryGetValue(title, out var list))
                {
                    titles[title] = list = [];
                }

                list.Add(Path.GetRelativePath(docs, file));
            }

            var parents = SchemaAreas.WithOther.Select(a => a.Title + " Tables").Append(FrontMatter.OverviewTitle)
                .ToList();

            parents.Where(p => titles.GetValueOrDefault(p)?.Count > 1)
                .Select(p => $"{p}: {string.Join(", ", titles[p])}").Should().BeEmpty(
                    "a parent title shared with another page makes the navigation attach children to the wrong page");
        }
    }
}