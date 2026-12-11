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

using System.Text;
using FluentAssertions;
using Jube.Rag.Chunking;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class MarkdownEscapeTests
    {
        [Fact]
        public void AppendCodeBlockUsesThreeBackticksWhenContentHasNone()
        {
            var sb = new StringBuilder();

            MarkdownEscape.AppendCodeBlock(sb, "plain content", "csharp");

            sb.ToString().Should().Contain("```csharp\n");
        }

        [Fact]
        public void AppendCodeBlockWidensTheFenceWhenContentAlreadyContainsThreeBackticks()
        {
            var sb = new StringBuilder();
            const string content = "some code\n```\nnested fence\n```";

            MarkdownEscape.AppendCodeBlock(sb, content, null);

            var text = sb.ToString();
            text.Should().Contain("````\n", "the fence must be longer than any run already inside the content");
        }

        [Fact]
        public void AppendCodeBlockWidensBeyondALongerExistingRun()
        {
            var sb = new StringBuilder();
            const string content = "here's a run: `````` (six backticks)";

            MarkdownEscape.AppendCodeBlock(sb, content, null);

            var lines = sb.ToString().Split('\n');
            lines[0].Length.Should().Be(7, "the fence must be one longer than the six-backtick run inside the content");
        }

        [Fact]
        public void AppendCodeBlockOmitsTheLanguageTagWhenNoneGiven()
        {
            var sb = new StringBuilder();

            MarkdownEscape.AppendCodeBlock(sb, "content", null);

            sb.ToString().Should().StartWith("```\n");
        }

        [Fact]
        public void InlineCodeUsesOneBacktickForPlainContent()
        {
            MarkdownEscape.InlineCode("Foo.cs").Should().Be("`Foo.cs`");
        }

        [Fact]
        public void InlineCodeWidensWhenContentContainsABacktick()
        {
            var result = MarkdownEscape.InlineCode("Sparse`1.cs");

            result.Should().StartWith("``").And.EndWith("``");
        }

        [Fact]
        public void InlineCodePadsWithASpaceWhenContentStartsWithABacktick()
        {
            var result = MarkdownEscape.InlineCode("`leading");

            result.Should().Contain("` `leading");
        }

        [Fact]
        public void InlineCodeHandlesEmptyContent()
        {
            var act = () => MarkdownEscape.InlineCode("");

            act.Should().NotThrow();
            MarkdownEscape.InlineCode("").Should().Be("`  `");
        }
    }
}