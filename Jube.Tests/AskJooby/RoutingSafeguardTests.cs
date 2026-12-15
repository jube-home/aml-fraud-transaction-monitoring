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

using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Models;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class RoutingSafeguardTests
    {
        private static EmbeddingScores Scores(params (string Agent, double Score)[] values)
        {
            var map = new Dictionary<string, double>();

            foreach (var (agent, score) in values)
            {
                map[agent] = score;
            }

            return new EmbeddingScores(map, 1, 1);
        }

        private static ConversationRoutingContext Context(AgentRoutingStage? stage, bool declined = false) =>
            new("case-analyst", "Here are the cases.", true, 200, 0.5, stage, declined);

        private static readonly RoutingRule[] candidates =
        [
            new("case-analyst", [], [], "cases"), new("model-admin", [], [], "models")
        ];

        [Theory]
        [InlineData("I can only help with cases, that is outside my scope.", true)]
        [InlineData("I do not have a tool for that here.", true)]
        [InlineData("That belongs with another specialist.", true)]
        [InlineData("There are 12 open cases, the oldest is SMK-1.", false)]
        [InlineData("", false)]
        public void AReplyThatSaysTheRequestIsOutOfScopeIsRecognisedAsADecline(string reply, bool expected)
        {
            RoutingSafeguard.IsDecline(reply).Should().Be(expected);
        }

        [Fact]
        public void AModelPickFarFromTheQuestionInMeaningIsCorrectedToTheCloserAgent()
        {
            RoutingSafeguard.ReviewModelPick("model-admin", Scores(("case-analyst", 0.78), ("model-admin", 0.40)))
                .Should().Be("case-analyst");
        }

        [Fact]
        public void AModelPickThatIsReasonablyCloseOrWhereNothingIsCloseIsLeftAlone()
        {
            RoutingSafeguard.ReviewModelPick("model-admin", Scores(("case-analyst", 0.72), ("model-admin", 0.68)))
                .Should().BeNull();

            RoutingSafeguard.ReviewModelPick("model-admin", Scores(("case-analyst", 0.55), ("model-admin", 0.10)))
                .Should().BeNull();

            RoutingSafeguard.ReviewModelPick("case-analyst", Scores(("case-analyst", 0.9))).Should().BeNull();
        }

        [Fact]
        public void TwoAgentsScoringAlmostTheSameAreAmbiguous()
        {
            RoutingSafeguard.IsAmbiguous(Scores(("a", 0.85), ("b", 0.84))).Should().BeTrue();
            RoutingSafeguard.IsAmbiguous(Scores(("a", 0.90), ("b", 0.70))).Should().BeFalse();
        }

        [Theory]
        [InlineData(AgentRoutingStage.Model, false)]
        [InlineData(AgentRoutingStage.Default, false)]
        [InlineData(AgentRoutingStage.Safeguard, false)]
        [InlineData(AgentRoutingStage.Pattern, true)]
        [InlineData(AgentRoutingStage.Embedding, true)]
        public void OnlyARouteDecidedByARuleOrByMeaningIsTrustedEnoughToStick(AgentRoutingStage stage, bool trusted)
        {
            RoutingSafeguard.IsTrusted(stage).Should().Be(trusted);
        }

        [Fact]
        public void AFollowUpSticksToTheAgentOfATrustedRoute()
        {
            ConversationRouting.Decide("and the next one?", Context(AgentRoutingStage.Embedding), candidates, null)
                .Should().Be("case-analyst");
        }

        [Theory]
        [InlineData(AgentRoutingStage.Model)]
        [InlineData(AgentRoutingStage.Safeguard)]
        public void AFollowUpDoesNotStickToARouteThatAModelGuessed(AgentRoutingStage stage)
        {
            ConversationRouting.Decide("and the next one?", Context(stage), candidates, null).Should().BeNull();
        }

        [Fact]
        public void AFollowUpDoesNotStickToAnAgentThatSaidItWasOutOfScope()
        {
            ConversationRouting.Decide("and the next one?", Context(AgentRoutingStage.Embedding, true), candidates,
                    null)
                .Should().BeNull();
        }

        [Fact]
        public void AFollowUpDoesNotStickWhenAnotherAgentIsClearlyCloserEvenBelowTheConfidenceFloor()
        {
            ConversationRouting.Decide("and the next one?", Context(AgentRoutingStage.Embedding), candidates,
                Scores(("case-analyst", 0.30), ("model-admin", 0.72))).Should().BeNull();
        }

        [Fact]
        public async Task TheAgentThatDeclinedIsNotChosenAgainEvenWhenTheModelNamesItAsync()
        {
            var available = AgentDefinitions.Available(_ => true, true);
            var chat = new CountingRoutingChatClient("case-analyst");

            var agent = await AgentRouter.RouteAsync("tell me about the thing", chat, null, available,
                conversation: Context(AgentRoutingStage.Embedding, true));

            agent.Should().NotBe("case-analyst");
        }
    }
}