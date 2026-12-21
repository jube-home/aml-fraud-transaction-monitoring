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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class AcceptedScanFindingsDocumentedConventionTests
    {
        private static readonly string acceptedPath =
            Path.Combine(PenTestPaths.RepositoryRoot, ".github", "zap", "accepted.json");

        private static readonly string pagePath = Path.Combine(PenTestPaths.RepositoryRoot, "docs", "Developers",
            "Testing", "AcceptedScanFindings.md");

        private static readonly string codeQlAcceptedPath =
            Path.Combine(PenTestPaths.RepositoryRoot, ".github", "codeql", "accepted.json");

        private static string[] AddressesOfTheAcceptedFile()
        {
            using var document = JsonDocument.Parse(File.ReadAllText(acceptedPath));

            return [.. document.RootElement.EnumerateArray().Select(e => e.GetProperty("uri").GetString()!)];
        }

        [Fact]
        public void EveryAcceptedFindingHasASectionOnThePage()
        {
            var page = File.ReadAllText(pagePath);

            var missing = AddressesOfTheAcceptedFile()
                .Where(uri => !page.Contains($"`{uri}`", StringComparison.Ordinal))
                .ToList();

            missing.Should().BeEmpty(
                "an entry of accepted.json is a finding the pipeline no longer fails on, and the page is where the reason for that is told to the reader");
        }

        [Fact]
        public void ThePageHasNoSectionWithoutAnAcceptedFinding()
        {
            var sections = File.ReadAllLines(pagePath)
                .Count(line => line.StartsWith("### ", StringComparison.Ordinal));

            sections.Should().Be(AddressesOfTheAcceptedFile().Length,
                "a section on the page with no entry in accepted.json describes a finding the pipeline does not accept");
        }

        [Fact]
        public void EveryAcceptedCodeQlFindingIsOnThePage()
        {
            var page = File.ReadAllText(pagePath);

            using var document = JsonDocument.Parse(File.ReadAllText(codeQlAcceptedPath));

            var missing = document.RootElement.EnumerateArray()
                .Select(e => e.GetProperty("path").GetString()!)
                .Where(path => !page.Contains($"`{path}`", StringComparison.Ordinal))
                .ToList();

            missing.Should().BeEmpty("an accepted CodeQL finding is told to the reader with its reason, as a ZAP one is");
        }

        [Fact]
        public void EveryAcceptedFindingNamesADateItIsReviewedBy()
        {
            using var document = JsonDocument.Parse(File.ReadAllText(acceptedPath));

            var undated = document.RootElement.EnumerateArray()
                .Where(e => !e.TryGetProperty("review_by", out var date)
                            || !DateOnly.TryParseExact(date.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .Select(e => e.GetProperty("pluginid").GetString())
                .ToList();

            undated.Should().BeEmpty("an accepted finding that nobody has to look at again is a finding forgotten");
        }
    }
}
