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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Documentation
{
    [Trait("Category", "Unit")]
    public sealed partial class WireFormatDocumentationTests
    {
        [GeneratedRegex("ahead|prefetch", RegexOptions.IgnoreCase)]
        private static partial Regex FetchAhead();

        private static string Page(params string[] path)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "docs")))
            {
                directory = directory.Parent;
            }

            return MarkdownText.Unwrapped(MarkdownText.Unpadded(
                File.ReadAllText(Path.Combine([directory.Required().FullName, "docs", .. path, "index.md"]))));
        }

        private static string WireFormat()
        {
            return Page("Concepts", "API", "WireFormat");
        }

        private static string[] Blocks(string text)
        {
            return
            [
                .. text.Split('\n')
                    .Aggregate(new System.Collections.Generic.List<string> { string.Empty }, (blocks, line) =>
                    {
                        if (line.StartsWith('|'))
                        {
                            blocks.Add(line);
                            blocks.Add(string.Empty);
                        }
                        else if (line.Trim().Length == 0)
                        {
                            blocks.Add(string.Empty);
                        }
                        else
                        {
                            blocks[^1] = (blocks[^1] + " " + line.Trim()).Trim();
                        }

                        return blocks;
                    })
                    .Where(block => block.Length > 0)
            ];
        }

        private static string Section(string number)
        {
            var page = Page("Developers", "VueProtocols");
            var match = Regex.Match(page, $@"^## {number}\. .*?(?=^## |\z)",
                RegexOptions.Multiline | RegexOptions.Singleline);

            match.Success.Should().BeTrue($"the page has a section {number}");

            return match.Value;
        }

        [Fact]
        public void TheWireFormatPageSaysARequestNamingAnotherSchemaIsAnswered412WithTheCurrentOne()
        {
            Blocks(WireFormat()).Should().Contain(block =>
                block.Contains("412") && block.Contains("X-Wire-Schema"));
        }

        [Fact]
        public void TheWireFormatErrorTableDoesNotSayEvery412IsAChangedRecord()
        {
            var rows = Blocks(WireFormat())
                .Where(block => block.StartsWith('|') && block.Contains("412"))
                .ToList();

            rows.Should().NotBeEmpty();
            rows.Should().Contain(row => row.Contains("schema", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void TheWireFormatPageSaysSealedResponsesAreNotStoredAndCarryNoEntityTag()
        {
            Blocks(WireFormat()).Should().Contain(block =>
                block.Contains("no-store") && block.Contains("ETag"));
        }

        [Fact]
        public void TheVueProtocolsPageSaysTheFormModelTagIncludesTheWireSchemaHash()
        {
            var section = Section("5");

            section.Should().Contain("ETag");
            section.Should().ContainEquivalentOf("wire schema");
        }

        [Theory]
        [InlineData("5")]
        [InlineData("6")]
        public void TheVueProtocolsPageSaysTheTypeModelsAreFetchedAheadOnceTheShellIsReady(string number)
        {
            var section = Section(number);

            FetchAhead().IsMatch(section).Should()
                .BeTrue($"section {number} describes the fetch ahead");
            section.Should().ContainEquivalentOf("shell");
        }
    }
}