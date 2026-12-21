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

using System.Linq;
using FluentAssertions;
using Jube.Service.AskJoobyConversation;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "Unit")]
    public sealed class CompactionSummaryTests
    {
        private const string Ask = "Run the exhaustive search on model 14, but only for transactions over 500 GBP";

        private const string WellFormed =
            "## Current goal\nFind the best classifier for model 14.\n\n"
            + "## Constraints and user instructions\nOnly transactions over 500 GBP.\n\n"
            + "## Established facts\nDataset 9 is confirmed.\n\n"
            + "## Tried and failed\nThe first search ran out of rows.\n\n"
            + "## Open threads and next step\nRerun with a lower floor.\n\n"
            + "## Last user ask (verbatim)\nthe model's own paraphrase that must not survive";

        [Fact]
        public void ThePromptNamesEverySectionExceptTheLastAskWhichCodeAdds()
        {
            var prompt = CompactionSummary.BuildPrompt("User: hello", true);

            foreach (var heading in CompactionSummary.Headings.Take(5))
            {
                prompt.Should().Contain("## " + heading);
            }

            prompt.Should().Contain("User: hello").And.Contain("added separately");
        }

        [Fact]
        public void TheUnstructuredPromptIsTheOldPlainProseOne()
        {
            CompactionSummary.BuildPrompt("User: hello", false).Should().Contain("plain prose, no preamble");
        }

        [Fact]
        public void AWellFormedSummaryKeepsItsSectionsAndTheLastAskIsReplacedByTheVerbatimOne()
        {
            var summary = CompactionSummary.Finish(WellFormed, Ask, true);

            foreach (var heading in CompactionSummary.Headings)
            {
                summary.Should().Contain("## " + heading);
            }

            summary.Should().Contain("Dataset 9 is confirmed.");
            summary.Should().EndWith("## Last user ask (verbatim)\n" + Ask);
            summary.Should().NotContain("paraphrase");
        }

        [Fact]
        public void AMissingHeadingIsAddedWithNoneRecordedRatherThanLeftOut()
        {
            var summary = CompactionSummary.Finish("## Current goal\nFind a classifier.", Ask, true);

            summary.Should().Contain("## Tried and failed\n" + CompactionSummary.NoneRecorded);
            summary.Should().Contain("## Established facts\n" + CompactionSummary.NoneRecorded);
            summary.Should().EndWith(Ask);
        }

        [Fact]
        public void ProseWithoutAnyHeadingIsKeptUnderEstablishedFacts()
        {
            var summary = CompactionSummary.Finish("The user wants model 14 searched.", Ask, true);

            summary.Should().Contain("## Established facts\nThe user wants model 14 searched.");
            summary.Should().Contain("## Current goal\n" + CompactionSummary.NoneRecorded);
        }

        [Fact]
        public void HeadingsWrittenWithNumbersAndColonsAreStillRecognised()
        {
            var summary = CompactionSummary.Finish("### 1. Current goal:\nFind it.\n### 3) Established facts\nFact.",
                Ask, true);

            summary.Should().Contain("## Current goal\nFind it.").And.Contain("## Established facts\nFact.");
        }

        [Fact]
        public void UnstructuredSummariesAreReturnedAsTheModelWroteThem()
        {
            CompactionSummary.Finish("  just prose  ", Ask, false).Should().Be("just prose");
        }

        [Fact]
        public void AnEmptyLastAskIsRecordedAsNoneRecorded()
        {
            CompactionSummary.Finish(WellFormed, "", true).Should().EndWith(CompactionSummary.NoneRecorded);
        }
    }
}