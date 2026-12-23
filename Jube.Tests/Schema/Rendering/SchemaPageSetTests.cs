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
using Jube.Data.Reporting;
using Jube.Schema.Constitution;
using Jube.Schema.Reading;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Exceptions;
using Xunit;

namespace Jube.Test.Schema.Rendering
{
    [Trait("Category", "Unit")]
    public sealed class SchemaPageSetTests
    {
        private static Jube.Schema.Poco.Models.JoinedSchema Joined()
        {
            return SchemaConstitution.Join(typeof(Jube.Data.Poco.TenantRegistry).Assembly);
        }

        [Fact]
        public void EveryRenderedTableBelongsToExactlyOneAreaAndOtherHoldsNoMoreThanTheLimit()
        {
            var tables = Joined().Relations.Where(SchemaPageBuilder.IsRendered).Select(r => r.Relation.Name).ToList();

            var areas = tables.GroupBy(SchemaAreas.For).ToDictionary(g => g.Key, g => g.Count());

            areas.Values.Sum().Should().Be(tables.Count);
            areas.GetValueOrDefault(SchemaAreas.Other).Should().BeLessThanOrEqualTo(SchemaAreas.MaximumInOther,
                "a new kind of table must be given an area rather than collected in Other");
            SchemaAreas.All.Select(a => a.Directory).Should().OnlyHaveUniqueItems();
            SchemaAreas.All.Select(a => a.Title).Should().OnlyHaveUniqueItems();
            SchemaAreas.All.Select(a => a.NavOrder).Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void EveryAreaDirectoryAndTableFileNameIsSafeOnEveryFileSystem()
        {
            var pages = SchemaPageBuilder.Build(Joined());

            foreach (var page in pages)
            {
                page.Path.Should().MatchRegex(@"^docs/Schema(/[A-Za-z0-9_]+)*(/index|/[A-Za-z0-9_\-]+)?\.md$",
                    page.Path);
                page.Path.Should().NotContain("..").And.NotContain("\\").And.NotContain(" ");
            }

            pages.Select(p => p.Path.ToLowerInvariant()).Should()
                .OnlyHaveUniqueItems("case-insensitive file systems must not collide");
        }

        [Theory]
        [InlineData("Plain_Name1", "Plain_Name1")]
        [InlineData("index", "index-table")]
        [InlineData("Index", "Index-table")]
        [InlineData("a b", "a-u0020-b")]
        [InlineData("a/b", "a-u002f-b")]
        [InlineData("a\\b", "a-u005c-b")]
        [InlineData("..", "-u002e--u002e-")]
        [InlineData("Ünï", "-u00dc-n-u00ef-")]
        [InlineData("a\"b", "a-u0022-b")]
        public void ARelationNameBecomesAFileNameWithNoPathSeparatorOrSpecialCharacter(string relation, string expected)
        {
            PagePath.FileName(relation).Should().Be(expected);
        }

        [Fact]
        public void TwoRelationsWhoseNamesDifferOnlyByCaseAreRefusedBecauseTheirPagesWouldCollide()
        {
            var act = () => SyntheticPages.Pages("""CREATE TABLE "Thing" ("Id" integer)""",
                """CREATE TABLE "THING" ("Id" integer)""");

            act.Should().Throw<UnrenderableSchemaException>().WithMessage("*case*");
        }

        [Fact]
        public void TwoBuildsOfTheRealSchemaAreByteIdentical()
        {
            var first = SchemaPageBuilder.Build(Joined());
            var second = SchemaPageBuilder.Build(Joined());

            first.Length.Should().Be(second.Length).And.BeGreaterThan(380);
            first.Zip(second).Should().OnlyContain(pair =>
                pair.First.Path == pair.Second.Path && pair.First.Content == pair.Second.Content);
        }

        [Fact]
        public void EverySqlStatementOnEveryPageParsesWithThePostgresParser()
        {
            var failures = new List<string>();

            foreach (var page in SchemaPageBuilder.Build(Joined()))
            {
                try
                {
                    SchemaPageReader.Statements(page).Should().NotBeNull();
                }
                catch (InvalidDataException exception)
                {
                    failures.Add($"{page.Path}: {exception.Message}");
                }
            }

            failures.Should().BeEmpty();
        }

        [Fact]
        public void ATableDeniedToDynamicSqlSaysSoOnItsPageAndAnotherTableSaysItMayBeRead()
        {
            var pages = SchemaPageBuilder.Build(Joined()).ToDictionary(p => p.Path);

            pages["docs/Schema/Security/UserRegistry.md"].Content.Should()
                .Contain("Dynamic SQL may not read the UserRegistry table.");
            pages["docs/Schema/Cases/Case.md"].Content.Should().Contain("Dynamic SQL may read the Case table.");

            foreach (var joined in Joined().Relations.Where(SchemaPageBuilder.IsRendered))
            {
                var page = pages.Values.Single(p =>
                    p.Path.EndsWith($"/{PagePath.FileName(joined.Relation.Name)}.md", StringComparison.Ordinal) &&
                    !p.Path.EndsWith("/index.md", StringComparison.Ordinal));

                page.Content.Contains($"Dynamic SQL may not read the {joined.Relation.Name} table.",
                        StringComparison.Ordinal)
                    .Should().Be(PostgresSqlValidator.IsDeniedRelation(joined.Relation.Name), joined.Relation.Name);
            }
        }

        [Fact]
        public void EveryTablePageHasTheHeadingsThatNameTheTableSoAChunkStandsAlone()
        {
            var pages = SchemaPageBuilder.Build(Joined());

            foreach (var name in Joined().Relations.Where(SchemaPageBuilder.IsRendered)
                         .Select(joined => joined.Relation.Name))
            {
                var page = pages.Single(p =>
                    p.Path.EndsWith($"/{PagePath.FileName(name)}.md", StringComparison.Ordinal) &&
                    !p.Path.EndsWith("/index.md", StringComparison.Ordinal));

                page.Content.Should().Contain($"\n# {name}\n", name);

                foreach (var section in new[] { "columns", "indexes", "relationships", "code" })
                {
                    page.Content.Should().Contain($"\n## {name} {section}\n", name);
                }
            }
        }

        [Fact]
        public void EveryTablePageCarriesTheFrontMatterTheDocumentationSiteNeedsToPlaceItInTheNavigation()
        {
            foreach (var page in SchemaPageBuilder.Build(Joined()))
            {
                var match = Regex.Match(page.Content, @"\A---\n(?<yaml>.*?)\n---\n", RegexOptions.Singleline,
                    TimeSpan.FromSeconds(5));

                match.Success.Should().BeTrue(page.Path);

                var keys = match.Groups["yaml"].Value.Split('\n').Select(l => l.Split(':')[0]).ToList();

                keys.Should().Contain(["layout", "title", "generated"], page.Path);

                if (page.Path == "docs/Schema/index.md")
                {
                    keys.Should().Contain(["nav_order", "has_children"]).And.NotContain("parent");
                }
                else if (page.Path.EndsWith("/index.md", StringComparison.Ordinal))
                {
                    keys.Should().Contain(["nav_order", "has_children", "parent"]).And.NotContain("grand_parent");
                }
                else
                {
                    keys.Should().Contain(["parent", "grand_parent"]).And.NotContain("has_children").And
                        .NotContain("nav_order");
                }
            }
        }

        [Fact]
        public void TheParentOfEveryTablePageIsTheTitleOfItsAreaPageAndTheGrandParentIsTheOverview()
        {
            var pages = SchemaPageBuilder.Build(Joined());
            var titles = pages.ToDictionary(p => p.Path,
                p => Regex.Match(p.Content, @"^title: (.*)$", RegexOptions.Multiline, TimeSpan.FromSeconds(5)).Groups[1]
                    .Value.Trim('"'));

            foreach (var page in pages.Where(p =>
                         p.Path != "docs/Schema/index.md" && !p.Path.EndsWith("/index.md", StringComparison.Ordinal)))
            {
                var directory = Path.GetDirectoryName(page.Path)!.Replace('\\', '/');
                var parent = Regex
                    .Match(page.Content, @"^parent: (.*)$", RegexOptions.Multiline, TimeSpan.FromSeconds(5)).Groups[1]
                    .Value.Trim('"');
                var grand = Regex
                    .Match(page.Content, @"^grand_parent: (.*)$", RegexOptions.Multiline, TimeSpan.FromSeconds(5))
                    .Groups[1].Value.Trim('"');

                parent.Should().Be(titles[$"{directory}/index.md"], page.Path);
                grand.Should().Be(titles["docs/Schema/index.md"], page.Path);
            }
        }

        [Fact]
        public void EveryRelativeLinkOnEveryPageLeadsToAPageThatExists()
        {
            var pages = SchemaPageBuilder.Build(Joined());
            var paths = pages.Select(p => p.Path).ToHashSet(StringComparer.Ordinal);

            foreach (var page in pages)
            {
                foreach (Match link in Regex.Matches(page.Content, @"\]\((?<target>[^)#]+\.md)\)", RegexOptions.None,
                             TimeSpan.FromSeconds(5)))
                {
                    var resolved = Path.GetFullPath(Path.Join("/" + Path.GetDirectoryName(page.Path),
                            link.Groups["target"].Value))
                        .TrimStart('/');

                    paths.Should().Contain(resolved, $"{page.Path} links to {link.Groups["target"].Value}");
                }
            }
        }

        [Fact]
        public void NoPageMentionsASequenceBecauseTheSchemaDoesNotModelThem()
        {
            SchemaPageBuilder.Build(Joined()).Where(p => Regex.IsMatch(p.Content, @"nextval|_seq\b|CREATE SEQUENCE",
                    RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5)))
                .Select(p => p.Path).Should().BeEmpty();
        }

        [Fact]
        public void ThePageForAnExcludedRunnerTableIsNotWrittenButThePartitionsOfCacheSetHashAreOnItsPage()
        {
            var pages = SchemaPageBuilder.Build(Joined());

            pages.Select(p => p.Path).Should().NotContain(p => p.EndsWith("/VersionInfo.md", StringComparison.Ordinal));
            pages.Single(p => p.Path.EndsWith("/CacheSetHash.md", StringComparison.Ordinal)).Content.Should()
                .Contain("PARTITION OF \"CacheSetHash\"");
        }

        [Fact]
        public void EveryRenderedRelationHasAPageAndTheAreaListsAreComplete()
        {
            var pages = SchemaPageBuilder.Build(Joined());
            var rendered = Joined().Relations.Where(SchemaPageBuilder.IsRendered).Select(r => r.Relation.Name).ToList();

            foreach (var name in rendered)
            {
                pages.Count(p => p.Path.EndsWith($"/{PagePath.FileName(name)}.md", StringComparison.Ordinal) &&
                                 !p.Path.EndsWith("/index.md", StringComparison.Ordinal)).Should().Be(1, name);
            }

            pages.Where(p => p.Path.EndsWith("/index.md", StringComparison.Ordinal) && p.Path != "docs/Schema/index.md")
                .Sum(p => Regex.Count(p.Content, @"^- \[", RegexOptions.Multiline, TimeSpan.FromSeconds(5))).Should()
                .Be(rendered.Count);
        }
    }
}