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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Service.Process.Library;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "ProcessDocs")]
    public sealed class ProcessScenarioDocsTests
    {
        private static readonly string[] shotKeys = ["id", "route", "steps", "frame", "state", "conveys", "alt"];

        private static readonly string[] baseCases =
            ["PRC-CLOSE-1", "PRC-CLOSE-2", "PRC-CLOSE-3", "PRC-CLOSE-4", "PRC-REOPEN-1", "PRC-REOPEN-2"];

        public static IEnumerable<object[]> Slugs()
        {
            return ProcessScenarioCatalogue.All.Select(s => new object[] { s.Slug });
        }

        internal static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Join(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
        }

        internal static string PageFile(string slug)
        {
            return Path.Join(Root(), "docs", "Configuration", "Models", "Processes", "Scenarios", slug, "index.md");
        }

        internal static string Page(string slug)
        {
            return File.ReadAllText(PageFile(slug)).Replace("\r\n", "\n");
        }

        private static string Slug(string heading)
        {
            var text = Regex.Replace(heading.Trim().ToLowerInvariant(), @"[`*_]", "");
            text = Regex.Replace(text, @"[^\p{L}\p{N}\s-]", "");

            return Regex.Replace(text, @"\s", "-");
        }

        private static HashSet<string> Anchors(string file)
        {
            return
            [
                .. File.ReadAllLines(file).Where(l => Regex.IsMatch(l, @"^#{1,6}\s"))
                    .Select(l => Slug(l.TrimStart('#')))
            ];
        }

        private static HashSet<string> RoutePatterns()
        {
            var source = File.ReadAllText(Path.Join(Root(), "Jube.App", "Vue", "src", "router", "index.ts"));
            var patterns = Regex.Matches(source, @"path:\s*['`]([^'`]+)['`]").Select(m => m.Groups[1].Value)
                .ToHashSet();

            var hubs = File.ReadAllText(Path.Join(Root(), "Jube.App", "Vue", "src", "layout", "adminHubs.ts"));

            foreach (Match hub in Regex.Matches(hubs, @"key:\s*'([a-zA-Z]+)'"))
            {
                patterns.Add($"/administration/hubs/{hub.Groups[1].Value}");
            }

            return patterns;
        }

        private static bool RouteExists(string route, HashSet<string> patterns)
        {
            var path = route.Split('?')[0].TrimEnd('/');

            if (path.Length == 0)
            {
                path = "/";
            }

            return patterns.Any(p => Regex.IsMatch(path, "^" + Regex.Replace(Regex.Escape(p
                       .Replace("/:caseId(\\d+)", "/\u0001")
                       .Replace("/:versionId(\\d+)?", "(/\u0002)?").Replace("/:id(\\d+)", "/\u0001")
                       .Replace("/:guid", "/\u0001")), "[\u0001\u0002]", "[^/]+") + "$"))
                   || patterns.Contains(path);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EveryRelativeLinkOnAScenarioPageResolvesToAnExistingPageAndHeading(string slug)
        {
            var file = PageFile(slug);
            var problems = new List<string>();

            foreach (var target in Regex.Matches(File.ReadAllText(file), @"\]\((?<target>[^)\s]+)\)")
                         .Select(link => link.Groups["target"].Value))
            {
                if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase) || target.StartsWith("mailto:"))
                {
                    continue;
                }

                var parts = target.Split('#', 2);
                var resolved = parts[0].Length == 0
                    ? file
                    : Path.GetFullPath(Path.Join(Path.GetDirectoryName(file)!, parts[0]));

                if (!File.Exists(resolved))
                {
                    problems.Add($"{target} does not exist");

                    continue;
                }

                if (parts is [_, { Length: > 0 }] && !Anchors(resolved).Contains(parts[1]))
                {
                    problems.Add($"{target}: no heading with that anchor");
                }
            }

            problems.Should().BeEmpty(slug);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EveryRouteAScenarioPageNamesIsARouteOfTheApp(string slug)
        {
            var page = Page(slug);
            var patterns = RoutePatterns();
            var routes = Regex.Matches(page, @"route=(/\S*)").Select(m => m.Groups[1].Value)
                .Concat(Regex.Matches(page, @"`(/(?:cases|models|tasks|administration)[A-Za-z0-9/_-]*)`")
                    .Select(m => m.Groups[1].Value))
                .Distinct().ToList();

            routes.Should().NotBeEmpty(slug);
            routes.Where(r => !RouteExists(r, patterns)).Should().BeEmpty(slug);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EveryShotMarkerOnAScenarioPageCarriesTheWholeVocabularyOfKeys(string slug)
        {
            var problems = new List<string>();

            foreach (var keys in Regex.Matches(Page(slug),
                             @"\{% comment %\}SHOT\s+(?<body>[\s\S]*?)\{% endcomment %\}")
                         .Select(marker => Regex.Matches(marker.Groups["body"].Value, @"(?:^|\n)\s*(?<k>[a-z]+)=")
                             .Select(m => m.Groups["k"].Value)
                             .ToList()))
            {
                problems.AddRange(shotKeys.Where(k => !keys.Contains(k)).Select(k => $"missing {k}"));
                problems.AddRange(keys.Where(k => !shotKeys.Contains(k)).Select(k => $"unknown {k}"));
                problems.AddRange(keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => $"repeated {g.Key}"));
            }

            problems.Should().BeEmpty(slug);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void TheWalkthroughIsNumberedStartsWithASignInAndNamesOnlySignersTheCatalogueKnows(string slug)
        {
            var scenario = ProcessScenarioCatalogue.All.Single(s => s.Slug == slug);
            var page = Page(slug);
            var walkthrough = Regex.Match(page, @"## Walkthrough\n(?<body>[\s\S]*?)(?=\n## )").Groups["body"].Value;
            var steps = Regex.Matches(walkthrough, @"^(\d+)\. (.+)$", RegexOptions.Multiline).ToList();

            steps.Should().NotBeEmpty(slug);
            steps.Select(s => int.Parse(s.Groups[1].Value)).Should().Equal(Enumerable.Range(1, steps.Count), slug);
            steps[0].Groups[2].Value.Should().Contain("Sign in as", slug);

            var named = Regex.Matches(walkthrough,
                    @"(?:[Ss]ign in as|as) `(?<user>Administrator|Reviewer|Supervisor|Analyst)`")
                .Select(m => m.Groups["user"].Value).Distinct().ToList();

            named.Should().OnlyContain(u => scenario.Signers.Contains(u), slug);

            var signedIn = Regex.Match(page, @"## Who signs in\n(?<body>[\s\S]*?)(?=\n## )").Groups["body"].Value;

            foreach (var signer in scenario.Signers)
            {
                signedIn.Should().Contain("`" + signer + "`", slug);
            }
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EveryCaseKeyAScenarioPageMentionsIsSeededByTheDemonstrationSeed(string slug)
        {
            var seeded = ProcessScenarioCatalogue.Cases.Select(c => c.Key).Concat(baseCases).ToHashSet();

            Regex.Matches(Page(slug), @"PRC-[A-Z]+-\d+").Select(m => m.Value).Distinct().Where(k => !seeded.Contains(k))
                .Should().BeEmpty(slug);
        }

        [Theory]
        [MemberData(nameof(Slugs))]
        public void EveryStepsTableMarkerNamesAProcessTheScenarioDeclaresAndTheLibraryHolds(string slug)
        {
            var scenario = ProcessScenarioCatalogue.All.Single(s => s.Slug == slug);
            var keys = Regex.Matches(Page(slug), @"<!-- steps:(?<key>[a-z-]+) -->").Select(m => m.Groups["key"].Value)
                .ToList();
            var library = ProcessLibrary.Definitions.Select(d => d.Key).ToHashSet();

            keys.Should().NotBeEmpty(slug);
            keys.Should().OnlyContain(k => scenario.Processes.Contains(k) && library.Contains(k), slug);
        }

        [Fact]
        public void EveryScenarioDirectoryHasACatalogueEntryAndEveryEntryADirectory()
        {
            var directories = Directory
                .GetDirectories(Path.Join(Root(), "docs", "Configuration", "Models", "Processes", "Scenarios"))
                .Select(Path.GetFileName).ToList();

            directories.Should().BeEquivalentTo(ProcessScenarioCatalogue.All.Select(s => s.Slug));
        }
    }
}