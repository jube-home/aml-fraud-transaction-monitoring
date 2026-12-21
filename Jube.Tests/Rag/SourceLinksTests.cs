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

using System.Linq;
using FluentAssertions;
using Jube.Rag.Documents;
using Jube.Rag.Links;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class SourceLinksTests
    {
        private static readonly SourceLinks jube = new(
            "https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master",
            "https://jube-home.github.io/aml-fraud-transaction-monitoring",
            "docs");

        [Fact]
        public void CodeFileLinksToItsGitHubBlobUrl()
        {
            jube.ForCode("Jube.Genetic/Population.cs").Should()
                .Be(
                    "https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Genetic/Population.cs");
        }

        [Fact]
        public void CodeLinkNeverCarriesALineAnchor()
        {
            jube.ForCode("Jube.Engine/Program.cs").Should().NotContain("#");
        }

        [Fact]
        public void DocPageUnderTheDocsRootLinksToThePublishedSite()
        {
            jube.ForDoc("docs/RuleTaxonomy/RuleTaxonomy.md", null).Should()
                .Be("https://jube-home.github.io/aml-fraud-transaction-monitoring/RuleTaxonomy/RuleTaxonomy.html");

            jube.ForDoc("docs/Concepts/index.md", null).Should()
                .Be("https://jube-home.github.io/aml-fraud-transaction-monitoring/Concepts/index.html");
        }

        [Fact]
        public void HeadingScopedChunkGetsThatHeadingsAnchor()
        {
            jube.ForDoc("docs/RuleTaxonomy/RuleTaxonomy.md", "Rule Taxonomy").Should()
                .EndWith("/RuleTaxonomy/RuleTaxonomy.html#rule-taxonomy");
        }

        [Fact]
        public void AnchorSlugMatchesKramdownsRules()
        {
            SourceLinks.Slug("Rule Taxonomy").Should().Be("rule-taxonomy");
            SourceLinks.Slug("`ArchiverWarning`").Should().Be("archiverwarning");
            SourceLinks.Slug("A. NuGet Packages (server-side, .NET)").Should()
                .Be("a-nuget-packages-server-side-net");
            SourceLinks.Slug("Response Time Pipeline: a lighter always-on alternative").Should()
                .Be("response-time-pipeline-a-lighter-always-on-alternative");

            SourceLinks.Slug(
                    "B. wwwroot Client-Side Dependencies (`Jube.App/wwwroot`) — non-NuGet, vendored static assets")
                .Should().Be("b-wwwroot-client-side-dependencies-jubeappwwwroot--non-nuget-vendored-static-assets");
        }

        [Fact]
        public void HeadingThatSlugsToNothingYieldsNoDanglingHash()
        {
            SourceLinks.Slug("???").Should().BeNull();
            jube.ForDoc("docs/index.md", "???").Should().NotEndWith("#");
        }

        [Fact]
        public void MarkdownOutsideTheDocsRootLinksToGitHubNotAPageThatWouldFourOhFour()
        {
            jube.ForDoc("Jube.Engine/README.md", null).Should()
                .Be("https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Engine/README.md");
        }

        [Fact]
        public void PathSegmentsAreEscapedButSeparatorsSurvive()
        {
            jube.ForCode("Jube.App/wwwroot/my file.js").Should()
                .Be(
                    "https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.App/wwwroot/my%20file.js");
        }

        [Fact]
        public void UnconfiguredBaseMeansNoLinkRatherThanARelativeOne()
        {
            SourceLinks.None.ForCode("Jube.Engine/Program.cs").Should().BeNull();
            SourceLinks.None.ForDoc("docs/index.md", "Welcome").Should().BeNull();
        }

        [Fact]
        public void RenderedChunksCarryTheLinkInTheirHashedContent()
        {
            var docs = MarkdownChunker.Chunk("docs/Concepts/index.md", """
                                                                       ---
                                                                       title: Concepts
                                                                       ---

                                                                       # Velocity

                                                                       Some prose about velocity.
                                                                       """, jube);

            var section = docs.First(c => c.Kind == "Section");
            section.Markdown.Should().Contain(
                "- **Link:** https://jube-home.github.io/aml-fraud-transaction-monitoring/Concepts/index.html#velocity");

            MarkdownChunker.Chunk("docs/Concepts/index.md", "# Velocity\n\nSome prose about velocity.")
                .Should().OnlyContain(c => !c.Markdown.Contains("**Link:**"));
        }
    }
}