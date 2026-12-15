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

using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class PresentationCheckTests
    {
        private const string Svg =
            "```svg\n<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"><rect width=\"10\" height=\"10\"/></svg>\n```";

        private const string Table = "| Name | Amount |\n| --- | ---: |\n| a | 1 |\n| b | 2 |";

        [Fact]
        public void AMessageWithATableAndOneWellFormedSvgBlockPasses()
        {
            var result = PresentationCheck.Check($"# Heading\n\n- one\n- two\n\n{Table}\n\n{Svg}\n");

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Passed);
            result.Finding.Should().Be(PresentationFinding.None);
        }

        [Fact]
        public void AMessageWithNoSvgBlockWarns()
        {
            var result = PresentationCheck.Check($"# Heading\n\n{Table}\n");

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Warning);
            result.Finding.Should().Be(PresentationFinding.SvgFenceMissing);
        }

        [Fact]
        public void AMessageWrappedWholeInAMarkdownFenceWarns()
        {
            var result = PresentationCheck.Check($"```markdown\n{Table}\n\n{Svg}\n```");

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Warning);
            result.Finding.Should().Be(PresentationFinding.WrappedInMarkdownFence);
        }

        [Fact]
        public void AThinkTagInTheTextFails()
        {
            var result = PresentationCheck.Check("<think>reasoning</think>\nAnswer");

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Failed);
            result.Finding.Should().Be(PresentationFinding.ThinkTag);
        }

        [Fact]
        public void RawHtmlInTheProseFails()
        {
            PresentationCheck.Check($"<div>hi</div>\n\n{Table}\n\n{Svg}").Finding.Should()
                .Be(PresentationFinding.RawHtml);
        }

        [Fact]
        public void ARemoteImageFails()
        {
            PresentationCheck.Check($"![x](https://host/x.png)\n\n{Table}\n\n{Svg}").Finding
                .Should().Be(PresentationFinding.RemoteImage);
        }

        [Fact]
        public void ATableWithARowOfTheWrongWidthFails()
        {
            PresentationCheck.Check("| a | b |\n| --- | --- |\n| 1 |\n\n" + Svg).Finding
                .Should().Be(PresentationFinding.TableMalformed);
        }

        [Fact]
        public void ASvgBlockThatIsNotXmlFails()
        {
            PresentationCheck.Check($"{Table}\n\n```svg\n<svg><rect></svg>\n```").Finding
                .Should().Be(PresentationFinding.SvgUnparsable);
        }
    }
}