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


using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Models;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "Unit")]
    public sealed class ConversationRoutingTests
    {
        private const string LongSubject =
            "Describe the retention schedule that applies to archived payment hold elements for the compliance team";

        private static readonly IReadOnlyList<RoutingRule> candidates = [.. RoutingRules.All];

        private static ConversationRoutingContext Context(string? last = "model-risk", bool enabled = true)
        {
            return new ConversationRoutingContext(last, "A reply.", enabled, 60, 0.6);
        }

        private static EmbeddingScores Scores(params (string Agent, double Score)[] scores)
        {
            return new EmbeddingScores(scores.ToDictionary(s => s.Agent, s => s.Score), 1, 1);
        }

        [Fact]
        public void WithStickyRoutingOffNothingIsKept()
        {
            ConversationRouting.Decide("yes", Context(enabled: false), candidates, null).Should().BeNull();
        }

        [Fact]
        public void WithNoPreviousAgentNothingIsKept()
        {
            ConversationRouting.Decide("yes", Context(null), candidates, null).Should().BeNull();
        }

        [Fact]
        public void TheGeneralistIsNeverKeptBecauseItIsWhatRoutingFallsBackTo()
        {
            ConversationRouting.Decide("yes", Context("general"), candidates, null).Should().BeNull();
        }

        [Fact]
        public void AnAgentThatIsNoLongerACandidateIsNotKept()
        {
            ConversationRouting.Decide("yes", Context("not-a-routable-agent"), candidates, null).Should().BeNull();
        }

        [Fact]
        public void AShortMessageStaysWithTheLastAgentEvenWithoutEmbeddings()
        {
            ConversationRouting.Decide("go on", Context(), candidates, null).Should().Be("model-risk");
        }

        [Fact]
        public void AShortMessageThatClearlyBelongsElsewhereIsRoutedThere()
        {
            var scores = Scores(("model-risk", 0.1), ("case-analyst", 0.9));

            ConversationRouting.Decide("List open cases", Context(), candidates, scores).Should().BeNull();
        }

        [Fact]
        public void AShortMessageWithOnlyWeakOtherScoresStays()
        {
            var scores = Scores(("model-risk", 0.2), ("case-analyst", 0.5));

            ConversationRouting.Decide("List open cases", Context(), candidates, scores).Should().Be("model-risk");
        }

        [Fact]
        public void ALongMessageThatPointsBackStays()
        {
            ConversationRouting.Decide(
                    "And apply the same settings to the second dataset we looked at, keeping the window as it was",
                    Context(), candidates, Scores(("model-risk", 0.1)))
                .Should().Be("model-risk");
        }

        [Fact]
        public void ALongMessageCloseEnoughInMeaningToTheLastAgentStays()
        {
            ConversationRouting.Decide(LongSubject, Context(), candidates, Scores(("model-risk", 0.65)))
                .Should().Be("model-risk");
        }

        [Fact]
        public void ALongMessageBelowTheFloorIsRoutedOnItsOwn()
        {
            ConversationRouting.Decide(LongSubject, Context(), candidates, Scores(("model-risk", 0.5)))
                .Should().BeNull();
        }

        [Fact]
        public void ALongMessageClearlyAboutAnotherSubjectIsRoutedThereEvenIfTheLastAgentIsAboveTheFloor()
        {
            ConversationRouting.Decide(LongSubject, Context(),
                    candidates, Scores(("model-risk", 0.65), ("case-analyst", 0.85)))
                .Should().BeNull();
        }

        [Fact]
        public void ALongSelfContainedMessageWithoutEmbeddingsIsRoutedOnItsOwn()
        {
            ConversationRouting.Decide(LongSubject, Context(), candidates, null).Should().BeNull();
        }
    }
}