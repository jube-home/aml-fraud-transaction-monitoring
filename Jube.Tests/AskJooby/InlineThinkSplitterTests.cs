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

using System.Text;
using FluentAssertions;
using Jube.AskJooby.Reasoning;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class InlineThinkSplitterTests
    {
        private static (string Content, string Reasoning) Run(params string[] deltas)
        {
            var splitter = new InlineThinkSplitter();
            var content = new StringBuilder();
            var reasoning = new StringBuilder();

            foreach (var delta in deltas)
            {
                var part = splitter.Feed(delta);
                content.Append(part.Content);
                reasoning.Append(part.Reasoning);
            }

            var rest = splitter.Finish();
            content.Append(rest.Content);
            reasoning.Append(rest.Reasoning);

            return (content.ToString(), reasoning.ToString());
        }

        [Fact]
        public void AWholeTagInOneDeltaIsSplit()
        {
            var (content, reasoning) = Run("<think>weighing it</think>The answer.");

            reasoning.Should().Be("weighing it");
            content.Should().Be("The answer.");
        }

        [Fact]
        public void TextWithNoTagPassesThroughUntouched()
        {
            var (content, reasoning) = Run("Plain ", "answer with a < sign.");

            content.Should().Be("Plain answer with a < sign.");
            reasoning.Should().BeEmpty();
        }

        [Fact]
        public void ATagSplitAtEveryCharacterBoundaryIsStillSplit()
        {
            const string whole = "<think>weighing it</think>The answer.";

            for (var cut = 1; cut < whole.Length; cut++)
            {
                var (content, reasoning) = Run(whole[..cut], whole[cut..]);

                reasoning.Should().Be("weighing it", $"cut at {cut}");
                content.Should().Be("The answer.", $"cut at {cut}");
            }
        }

        [Fact]
        public void TheTagsArriveOneCharacterAtATime()
        {
            var chars = new System.Collections.Generic.List<string>();

            foreach (var c in "<think>a b</think>done")
            {
                chars.Add(c.ToString());
            }

            var (content, reasoning) = Run(chars.ToArray());

            reasoning.Should().Be("a b");
            content.Should().Be("done");
        }

        [Fact]
        public void AnUnclosedTagAtTheEndOfTheStreamIsReasoning()
        {
            var (content, reasoning) = Run("Before<think>still thinking");

            content.Should().Be("Before");
            reasoning.Should().Be("still thinking");
        }

        [Fact]
        public void APartialTagLeftAtTheEndOfTheStreamIsContent()
        {
            var (content, reasoning) = Run("Is 1 <thi");

            content.Should().Be("Is 1 <thi");
            reasoning.Should().BeEmpty();
        }

        [Fact]
        public void TwoBlocksAreBothSplit()
        {
            var (content, reasoning) = Run("<think>one</think>A<think>two</think>B");

            reasoning.Should().Be("onetwo");
            content.Should().Be("AB");
        }

        [Fact]
        public void ATagInsideACodeFenceIsStillSplit()
        {
            var (content, reasoning) = Run("```\n<think>hidden</think>\n```");

            reasoning.Should().Be("hidden");
            content.Should().Be("```\n```");
        }

        [Fact]
        public void TheTagsAreMatchedWithoutRegardToCase()
        {
            var (content, reasoning) = Run("<THINK>loud</Think>quiet");

            reasoning.Should().Be("loud");
            content.Should().Be("quiet");
        }

        [Fact]
        public void WhitespaceAfterTheClosingTagIsDropped()
        {
            var (content, _) = Run("<think>x</think>\n\nThe answer.");

            content.Should().Be("The answer.");
        }

        [Fact]
        public void IdleIsTrueOnlyOutsideATagWithNothingHeld()
        {
            var splitter = new InlineThinkSplitter();
            splitter.Idle.Should().BeTrue();
            splitter.Feed("text <th");
            splitter.Idle.Should().BeFalse();
            splitter.Feed("ink>x");
            splitter.Idle.Should().BeFalse();
            splitter.Feed("</think>y");
            splitter.Idle.Should().BeTrue();
        }
    }
}
