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
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Test.Rag;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class GoldenCorpusTests
    {
        [Fact]
        public void TheEmbeddedCorpusLoadsWithAsks()
        {
            GoldenCorpus.Load().Asks.Should().NotBeEmpty();
        }

        [Fact]
        public void TheCorpusHasOneAskForEachRowOfTheCapabilityMatrix()
        {
            var path = Path.Combine(CommittedCorpus.RepositoryRoot(), "docs", "AskJooby", "capabilities.json");
            var rows = JObject.Parse(File.ReadAllText(path))["rows"]!.Select(s => (string)s["id"]!).ToList();

            GoldenCorpus.Load().Asks.Select(s => s.CapabilityId).Should().BeEquivalentTo(rows);
        }

        [Fact]
        public void TheHashIsSixtyFourLowerCaseHexCharactersAndStable()
        {
            var hash = GoldenCorpus.Hash();

            Regex.IsMatch(hash, "^[0-9a-f]{64}$").Should().BeTrue();
            GoldenCorpus.Hash().Should().Be(hash);
        }

        [Fact]
        public void ParseRejectsAnEmptyDocument()
        {
            var act = () => GoldenCorpus.Parse("null");

            act.Should().Throw<InvalidOperationException>();
        }
    }
}
