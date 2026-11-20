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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Routing.Models;
using Jube.Test.AskJooby.Scenario;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "AskJooby")]
    public sealed class ConversationRouterTests
    {
        private const string Subject = "Explain which variables drive the fraud classifier";
        private const string Reply = "The promoted classifier leans on velocity and device age.";

        private static readonly IReadOnlyDictionary<string, Jube.AskJooby.Agents.Basic.Models.AgentDefinition> agents =
            AgentDefinitions.Available(_ => true);

        private static ConversationRoutingContext After(string agent, string reply = Reply)
        {
            return new ConversationRoutingContext(agent, reply, true, 60, 0.6);
        }

        private sealed class Ledger : IAgentRoutingLedger
        {
            public AgentRoutingDecision? Last { get; private set; }

            public Task RecordAsync(AgentRoutingDecision decision, System.Threading.CancellationToken token = default)
            {
                Last = decision;

                return Task.CompletedTask;
            }
        }

        [Fact]
        public async Task AFollowUpStaysWithTheLastAgentAndNoModelIsAskedAsync()
        {
            var embedder = new ScriptedEmbeddingGenerator().Toward("yes, do that", "model-risk", 0.2);
            var chat = new ScriptedModelClient((_, _) => new ScriptStep.Text("unused"));
            var ledger = new Ledger();

            var agent = await AgentRouter.RouteAsync("yes, do that", chat, embedder, agents, default, null, null,
                ledger, null, After("model-risk"), new ExemplarEmbeddingCache());

            agent.Should().Be("model-risk");
            ledger.Last!.Stage.Should().Be(AgentRoutingStage.Conversation);
            ledger.Last.Score.Should().BeApproximately(0.2, 0.001);
            chat.UtilityPrompts.Should().BeEmpty();
        }

        [Fact]
        public async Task AClearChangeOfSubjectIsStillRoutedToItsOwnAgentAsync()
        {
            var ask = "List open cases from last week";
            var embedder = new ScriptedEmbeddingGenerator().Toward(ask, "case-analyst", 0.92);
            var ledger = new Ledger();

            var agent = await AgentRouter.RouteAsync(ask, new ScriptedModelClient((_, _) => new ScriptStep.Text("x")),
                embedder, agents, default, null, null, ledger, null, After("model-risk"),
                new ExemplarEmbeddingCache());

            agent.Should().Be("case-analyst");
            ledger.Last!.Stage.Should().Be(AgentRoutingStage.Embedding);
        }

        [Fact]
        public async Task WithStickyRoutingOffTheSameFollowUpFallsThroughToTheModelAsync()
        {
            var embedder = new ScriptedEmbeddingGenerator().Toward("yes, do that", "model-risk", 0.2);
            var chat = new ScriptedModelClient((_, _) => new ScriptStep.Text("unused"), utilityText: "model-risk");
            var ledger = new Ledger();
            var off = After("model-risk") with { StickyEnabled = false };

            var agent = await AgentRouter.RouteAsync("yes, do that", chat, embedder, agents, default, null, null,
                ledger, null, off, new ExemplarEmbeddingCache());

            agent.Should().Be("model-risk");
            ledger.Last!.Stage.Should().Be(AgentRoutingStage.Model);
            chat.UtilityPrompts.Should().ContainSingle();
        }

        [Fact]
        public async Task TheModelStageIsToldWhichAgentAnsweredLastAndHowItsReplyBeganAsync()
        {
            var reply = new string('a', 300) + "TAIL-THAT-MUST-BE-CUT";
            var chat = new ScriptedModelClient((_, _) => new ScriptStep.Text("unused"), utilityText: "general");
            var off = After("model-risk", reply) with { StickyEnabled = false };

            await AgentRouter.RouteAsync("please carry on with the analysis you described", chat, null, agents,
                default, null, null, null, null, off, new ExemplarEmbeddingCache());

            var prompt = chat.UtilityPrompts.Should().ContainSingle().Subject;

            prompt.Should().Contain("handled by model-risk");
            prompt.Should().Contain(new string('a', 300));
            prompt.Should().NotContain("TAIL-THAT-MUST-BE-CUT");
            prompt.Should().Contain("choose the same specialist");
        }

        [Fact]
        public async Task TheModelStageSaysNothingAboutAPreviousTurnWhenThereWasNoneAsync()
        {
            var chat = new ScriptedModelClient((_, _) => new ScriptStep.Text("unused"));

            await AgentRouter.RouteAsync(Subject, chat, null, agents, default, null, null, null, null, null,
                new ExemplarEmbeddingCache());

            chat.UtilityPrompts.Should().ContainSingle().Which.Should().NotContain("previous turn");
        }

        [Fact]
        public async Task ADomainAgentCanHandBackToTheGeneralistSoAGeneralFollowUpIsNotKeptAsync()
        {
            var ledger = new Ledger();

            var agent = await AgentRouter.RouteAsync("yes", new ScriptedModelClient((_, _) => new ScriptStep.Text("x")),
                null, agents, default, null, null, ledger, null, After("general"), new ExemplarEmbeddingCache());

            ledger.Last!.Stage.Should().NotBe(AgentRoutingStage.Conversation);
            agent.Should().Be("general");
        }
    }
}