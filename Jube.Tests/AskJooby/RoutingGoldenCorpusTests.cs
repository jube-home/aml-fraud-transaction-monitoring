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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Routing.Models;
using Jube.Test.AskJooby.Golden;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class RoutingGoldenCorpusTests
    {
        private static IEnumerable<GoldenAsk> Routed() => GoldenCorpus.Load().Asks.Where(a => a.ExpectedRoute is not null);

        private static IEnumerable<GoldenAsk> Unrouted() => GoldenCorpus.Load().Asks.Where(a => a.ExpectedRoute is null);

        [Fact]
        public async Task EveryGoldenAskThatExpectsARouteGetsItWithoutAModelBeingAskedAsync()
        {
            var available = AgentDefinitions.Available(_ => true, true);
            var misses = new List<string>();

            foreach (var ask in Routed())
            {
                var chat = new CountingRoutingChatClient();
                var ledger = new StageLedger();

                var routed = await AgentRouter.RouteAsync(ask.Ask, chat, null, available, ledger: ledger);

                if (routed != ask.ExpectedRoute || chat.Calls != 0 || ledger.Stage != AgentRoutingStage.Pattern)
                {
                    misses.Add($"{ask.Id} expected {ask.ExpectedRoute} got {routed} stage {ledger.Stage} model calls {chat.Calls}");
                }
            }

            misses.Should().BeEmpty();
        }

        [Fact]
        public void EveryExpectedRouteNamesAnAgentThatExistsAndIsNotInternal()
        {
            foreach (var ask in Routed())
            {
                AgentDefinitions.All.Should().ContainKey(ask.ExpectedRoute!, ask.Id);
                AgentDefinitions.All[ask.ExpectedRoute!].IsInternal.Should().BeFalse(ask.Id);
            }
        }

        [Fact]
        public void AnAskTheCorpusLeavesToTheRouterIsNotCapturedByAWordingRule()
        {
            var captured = Unrouted()
                .Select(a => (a.Id, Route: RoutingDirectRules.All.FirstOrDefault(r => r.Pattern.IsMatch(a.Ask))?.AgentType))
                .Where(x => x.Route is not null)
                .ToList();

            captured.Should().BeEmpty("a deliberately unrouted ask must reach the router, not a rule");
        }

        [Fact]
        public void NoSecondRuleDisagreesWithTheRouteOfAGoldenAskItWouldBeChosenAfter()
        {
            var disagreements = new List<string>();

            foreach (var ask in Routed())
            {
                var matches = RoutingDirectRules.All.Where(r => r.Pattern.IsMatch(ask.Ask)).Select(r => r.AgentType)
                    .Distinct().ToList();

                if (matches.Count > 1)
                {
                    disagreements.Add($"{ask.Id}: {string.Join(", ", matches)}");
                }
            }

            disagreements.Should().BeEmpty("overlapping rules make the route depend on the order of the families");
        }

        [Fact]
        public async Task TheScriptedRoutingAccuracyOnTheGoldenCorpusIsTotalAsync()
        {
            var routed = Routed().ToList();
            var available = AgentDefinitions.Available(_ => true, true);
            var correct = 0;

            foreach (var ask in routed)
            {
                var agent = await AgentRouter.RouteAsync(ask.Ask, new CountingRoutingChatClient(), null, available);

                if (agent == ask.ExpectedRoute)
                {
                    correct++;
                }
            }

            routed.Count.Should().BeGreaterThan(40);
            correct.Should().Be(routed.Count);
        }

        private sealed class StageLedger : IAgentRoutingLedger
        {
            public AgentRoutingStage? Stage { get; private set; }

            public Task RecordAsync(AgentRoutingDecision decision, System.Threading.CancellationToken token = default)
            {
                Stage = decision.Stage;

                return Task.CompletedTask;
            }
        }
    }
}
