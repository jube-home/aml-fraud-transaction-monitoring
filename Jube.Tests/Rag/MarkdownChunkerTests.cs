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
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class MarkdownChunkerTests
    {
        [Fact]
        public void EmptyDocumentProducesJustThePageChunk()
        {
            var chunks = MarkdownChunker.Chunk("docs/empty.md", "");

            chunks.Should().ContainSingle();
            chunks[0].Kind.Should().Be("Page");
            chunks[0].ParentHash.Should().BeNull();
        }

        [Fact]
        public void PageTitleDefaultsToTheFileNameWhenThereIsNoFrontMatter()
        {
            var chunks = MarkdownChunker.Chunk("docs/my-page.md", "Just some text, no heading.");

            chunks.Single(c => c.Kind == "Page").Name.Should().Be("my-page");
        }

        [Fact]
        public void FrontMatterTitleOverridesTheFileNameBasedDefault()
        {
            const string text = """
                                ---
                                title: "Custom Title"
                                ---
                                Body text.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "Page").Name.Should().Be("Custom Title");
        }

        [Fact]
        public void FrontMatterProducesItsOwnChunkParentedToThePage()
        {
            const string text = """
                                ---
                                title: "Page"
                                grand_parent: Configuration
                                parent: Models
                                ---
                                Body text.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var page = chunks.Single(c => c.Kind == "Page");
            var frontMatter = chunks.Single(c => c.Kind == "FrontMatter");

            frontMatter.ParentHash.Should().Be(page.Hash);
        }

        [Fact]
        public void NoFrontMatterMeansNoFrontMatterChunk()
        {
            var chunks = MarkdownChunker.Chunk("docs/page.md", "# Heading\nBody.");

            chunks.Should().NotContain(c => c.Kind == "FrontMatter");
        }

        [Fact]
        public void BreadcrumbIsBuiltFromGrandParentAndParentFrontMatter()
        {
            const string text = """
                                ---
                                title: "Boolean Extensions"
                                grand_parent: Configuration
                                parent: Models
                                ---
                                Body.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "Page").QualifiedName.Should()
                .Be("Configuration > Models > Boolean Extensions");
        }

        [Fact]
        public void AShortSectionsBodyAlsoIncludesItsOwnHeadingLineAsTheFirstLine()
        {
            const string text = "# Title\n\nSome content under the heading.";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "Section").Body.Should().StartWith("# Title");
        }

        [Fact]
        public void SingleHeadingWithNoNestedHeadingsProducesASectionButNoSectionGroup()
        {
            const string text = "# Title\n\nSome content under the heading.";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().NotContain(c => c.Kind == "SectionGroup");
            chunks.Should().ContainSingle(c => c.Kind == "Section");
        }

        [Fact]
        public void HeadingWithNestedHeadingsProducesASectionGroupContainerAsWellAsEachSection()
        {
            const string text = """
                                # Parent Heading
                                Intro text.

                                ## Child Heading
                                Child content.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().ContainSingle(c => c.Kind == "SectionGroup");
            chunks.Should().Contain(c => c.Kind == "Section" && c.Name == "Parent Heading");
            chunks.Should().Contain(c => c.Kind == "Section" && c.Name == "Child Heading");
        }

        [Fact]
        public void SectionParentHashPointsAtItsOwnSectionGroupWhenItHasOne()
        {
            const string text = """
                                # Parent Heading
                                Intro text.

                                ## Child Heading
                                Child content.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var group = chunks.Single(c => c.Kind == "SectionGroup");
            var childSection = chunks.Single(c => c is { Kind: "Section", Name: "Child Heading" });

            childSection.ParentHash.Should().Be(group.Hash);
        }

        [Fact]
        public void HeadingLevelFiveAndBelowStaysEmbeddedInItsEnclosingSection()
        {
            const string text = """
                                # Title
                                Intro.

                                ##### Not A Real Split Point
                                More text under the H5.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().NotContain(c => c.Name == "Not A Real Split Point");
            chunks.Single(c => c.Kind == "Section").Body.Should().Contain("Not A Real Split Point");
        }

        [Fact]
        public void HeadingLevelFourNowProducesItsOwnSectionInsteadOfStayingEmbedded()
        {
            const string text = """
                                # Title
                                Intro.

                                #### A Real Split Point
                                Content under the H4.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().Contain(c => c.Kind == "Section" && c.Name == "A Real Split Point");
        }

        [Fact]
        public void LongSectionSplitsIntoNumberedSectionPartsBeneathAWholeSectionContainer()
        {
            var paragraph = new string('x', 700);
            var text = $"# Title\n\n{paragraph}\n\n{paragraph}\n\n{paragraph}";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var parts = chunks.Where(c => c.Kind == "SectionPart").ToList();
            parts.Should().HaveCountGreaterThan(1);
            parts[0].Name.Should().MatchRegex(@"^Title \(part 1 of \d+\)$");

            var whole = chunks.Single(c => c is { Kind: "Section", Name: "Title" });
            whole.IsMatchTarget.Should().BeFalse("a Section with parts beneath it is read, not searched");
            parts.Should().OnlyContain(p => p.ParentHash == whole.Hash);
            parts.Should().OnlyContain(p => p.IsMatchTarget);
            whole.Body.Should().Contain(paragraph, "the container carries the heading's whole content");
        }

        [Fact]
        public void AnUnsplitSectionIsItselfTheMatchTarget()
        {
            var chunks = MarkdownChunker.Chunk("docs/page.md", "# Title\n\nShort enough to stand alone.");

            var section = chunks.Single(c => c.Kind == "Section");
            section.IsMatchTarget.Should().BeTrue();
            chunks.Single(c => c.Kind == "Page").IsMatchTarget.Should().BeFalse();
        }

        [Fact]
        public void TableRowsInASplitSectionHangOffTheSectionNotTheSubtreeAboveIt()
        {
            var paragraph = new string('x', 700);
            var text = $"# Title\n\n## Sub\n\n{paragraph}\n\n{paragraph}\n\n" +
                       "| Name | Detail |\n|------|--------|\n| Alpha | first |\n| Beta | second |\n";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var whole = chunks.Single(c => c is { Kind: "Section", Name: "Sub" });
            var rows = chunks.Where(c => c.Kind == "TableRow").ToList();

            rows.Should().HaveCount(2);
            rows.Should().OnlyContain(r => r.ParentHash == whole.Hash);
        }

        [Fact]
        public void AParagraphBiggerThanTheSplitTargetStaysWholeRatherThanBeingCutMidThought()
        {
            var hugeParagraph = new string('x', 5000);
            var text = $"# Title\n\n{hugeParagraph}";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var parts = chunks.Where(c => c.Kind == "SectionPart").ToList();
            parts.Should().Contain(p => p.Body.Length == 5000,
                "a paragraph over the split target is kept whole, never cut mid-word");
            parts.SelectMany(p => new[] { p.Body }).Should()
                .OnlyContain(body => body.Length <= 1000 || body.Length == 5000);
        }

        [Fact]
        public void TheHeadingLineItselfCountsAsALeadingFragmentOfTheSectionsOwnContent()
        {
            var text = $"# Title\n\n{new string('x', 5000)}";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var parts = chunks.Where(c => c.Kind == "SectionPart").ToList();
            parts.Should().Contain(p => p.Body == "# Title");
        }

        [Fact]
        public void ShortSectionUnderTheLimitStaysAsOneSection()
        {
            const string text = "# Title\n\nJust a short paragraph.";

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().ContainSingle(c => c.Kind == "Section");
        }

        [Fact]
        public void TableInsideASectionProducesOneTableRowChunkPerDataRow()
        {
            const string text = """
                                # Title

                                | Name | Value |
                                |------|-------|
                                | Foo  | 1     |
                                | Bar  | 2     |
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Count(c => c.Kind == "TableRow").Should().Be(2);
        }

        [Fact]
        public void TableRowIsLabeledUsingTheHeaderRow()
        {
            const string text = """
                                # Title

                                | Name | Value |
                                |------|-------|
                                | Foo  | 1     |
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var row = chunks.Single(c => c.Kind == "TableRow");
            row.Body.Should().Contain("**Name:** Foo").And.Contain("**Value:** 1");
        }

        [Fact]
        public void TableRowKeepsTheRawOriginalRowTextForGrepFidelity()
        {
            const string text = """
                                # Title

                                | Name | Value |
                                |------|-------|
                                | Foo  | 1     |
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "TableRow").Body.Should().Contain("Raw row:").And.Contain("| Foo  | 1     |");
        }

        [Fact]
        public void ABoldOnlySingleCellRowBecomesAGroupLabelInsteadOfADataRow()
        {
            const string text = """
                                # Title

                                | Name | Value |
                                |------|-------|
                                | **Group Label** |  |
                                | Foo  | 1     |
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var rows = chunks.Where(c => c.Kind == "TableRow").ToList();
            rows.Should().ContainSingle("the bold-only row is a label, not a data row");
            rows[0].Breadcrumb.Should().Contain("Group Label");
        }

        [Fact]
        public void EscapedPipeInACellIsNotTreatedAsAColumnSeparator()
        {
            const string text = """
                                # Title

                                | Name | Value |
                                |------|-------|
                                | Foo  | a\|b  |
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "TableRow").Body.Should().Contain("a|b");
        }

        [Fact]
        public void HeadingSyntaxInsideAFencedCodeBlockIsNotTreatedAsARealHeading()
        {
            const string text = """
                                # Real Heading

                                ```
                                # This looks like a heading but is inside a code fence
                                ```
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().NotContain(c => c.Name == "This looks like a heading but is inside a code fence");
            chunks.Single(c => c.Kind == "Section").Body.Should().Contain("# This looks like a heading");
        }

        [Fact]
        public void TableSyntaxInsideAFencedCodeBlockIsNotExtractedAsARealTable()
        {
            const string text = """
                                # Title

                                ```
                                | fake | table |
                                |------|-------|
                                | in   | code  |
                                ```
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().NotContain(c => c.Kind == "TableRow");
        }

        [Fact]
        public void DocChunkQualifiedNameCombinesBreadcrumbAndHeadingPath()
        {
            const string text = """
                                ---
                                title: "Page"
                                grand_parent: Configuration
                                parent: Models
                                ---
                                # Extensions

                                Some content.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            var section = chunks.Single(c => c.Kind == "Section");
            section.QualifiedName.Should().Be("Configuration > Models > Page > Extensions");
        }

        [Fact]
        public void UnterminatedFrontMatterDelimiterIsTreatedAsNoFrontMatterRatherThanThrowing()
        {
            const string text = "---\ntitle: broken\nno closing delimiter here";

            var act = () => MarkdownChunker.Chunk("docs/page.md", text);

            act.Should().NotThrow();
            act().Should().NotContain(c => c.Kind == "FrontMatter");
        }

        [Fact]
        public void UnterminatedCodeFenceDoesNotThrow()
        {
            const string text = "# Title\n\n```\nnever closed";

            var act = () => MarkdownChunker.Chunk("docs/page.md", text);

            act.Should().NotThrow();
        }

        [Fact]
        public void FrontMatterKeyWithNoValueIsIgnoredRatherThanProducingAnEmptyEntry()
        {
            const string text = """
                                ---
                                title: "Page"
                                emptykey:
                                ---
                                Body.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Single(c => c.Kind == "FrontMatter").Body.Should().NotContain("emptykey");
        }

        [Fact]
        public void FaqPageSplitsOnePerQuestionRegardlessOfTotalLength()
        {
            const string text = """
                                ---
                                title: "FAQ"
                                parent: FAQ
                                ---
                                ## Topic One

                                **Q: Does Jube have a fixed data model?**

                                A: No, it's flexible.

                                **Q: Can I send unmapped fields?**

                                A: Yes, they are dropped.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/faq.md", text);

            var parts = chunks.Where(c => c.Kind == "SectionPart").ToList();
            parts.Should().HaveCount(2, "each question is its own chunk, never packed with its neighbour");
            parts.Should().OnlyContain(p => p.IsMatchTarget);

            var container = chunks.Single(c => c is { Kind: "Section", Name: "Topic One" });
            container.IsMatchTarget.Should()
                .BeFalse("the container is read, not searched, same as the generic over-length path");
            parts.Should().OnlyContain(p => p.ParentHash == container.Hash);
        }

        [Fact]
        public void FaqEntryNameCarriesTheQuestionTextAsItsLabel()
        {
            const string text = """
                                ---
                                parent: FAQ
                                ---
                                ## Topic

                                **Q: Does Jube have a fixed data model?**

                                A: No.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/faq.md", text);

            chunks.Should().ContainSingle(c => c.Kind == "SectionPart")
                .Which.Name.Should().Be("Topic (Q 1 of 1: Does Jube have a fixed data model?)");
        }

        [Fact]
        public void FaqModeToleratesAQLineWithoutBoldWrapping()
        {
            const string text = """
                                ---
                                parent: FAQ
                                ---
                                ## Topic

                                **Q: Bolded question?**

                                A: First answer.

                                Q: Unbolded question

                                A: Second answer.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/faq.md", text);

            chunks.Count(c => c.Kind == "SectionPart").Should().Be(2,
                "a plain 'Q:' line is still recognised as a boundary, not merged into the previous entry");
        }

        [Fact]
        public void NonFaqPageWithQAndALinesUsesTheGenericLengthBasedSplitInstead()
        {
            const string text = """
                                ## Topic One

                                **Q: Does Jube have a fixed data model?**

                                A: No, it's flexible.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/page.md", text);

            chunks.Should().NotContain(c => c.Kind == "SectionPart");
            chunks.Should().ContainSingle(c => c.Kind == "Section" && c.IsMatchTarget);
        }

        [Fact]
        public void FaqPageSectionWithNoQuestionBoundaryFallsBackToTheGenericPath()
        {
            const string text = """
                                ---
                                parent: FAQ
                                ---
                                ## Just An Intro

                                Some ordinary prose with no questions in it at all.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/faq.md", text);

            chunks.Should().NotContain(c => c.Kind == "SectionPart");
            chunks.Should().ContainSingle(c => c.Kind == "Section" && c.Name == "Just An Intro" && c.IsMatchTarget);
        }

        [Fact]
        public void FaqDetectionIsCaseInsensitiveAndTrimmed()
        {
            const string text = """
                                ---
                                parent: "  faq  "
                                ---
                                ## Topic

                                **Q: One?**

                                A: Yes.

                                **Q: Two?**

                                A: Also yes.
                                """;

            var chunks = MarkdownChunker.Chunk("docs/faq.md", text);

            chunks.Count(c => c.Kind == "SectionPart").Should().Be(2);
        }
    }
}