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

using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Routing.Models;
using Jube.AskJooby.Security;
using Jube.Service.Agent.FunctionTools;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class CalculationDeskAgentDefinitionsTests
    {
        private const string Domain = "calculation-desk";

        private static readonly IReadOnlyList<string> supervisors =
        [
            .. AgentDefinitions.HierarchyDomainOf
                .Where(p => p.Value == Domain && p.Key.StartsWith(Domain + ".", StringComparison.Ordinal))
                .Select(p => p.Key)
        ];

        private static readonly IReadOnlyList<string> leaves =
        [
            .. AgentDefinitions.HierarchyDomainOf
                .Where(p => p.Value == Domain && !supervisors.Contains(p.Key))
                .Select(p => p.Key)
        ];

        private static readonly IReadOnlyList<string> agents = [Domain, .. supervisors, .. leaves];

        private static IReadOnlyList<string> Delegates(string agentType)
        {
            return
            [
                .. (AgentDefinitions.All[agentType].AllowedDelegates ?? []).Where(agents.Contains)
            ];
        }

        [Fact]
        public void TheAgentsHoldingFunctionToolsAreTheLeavesOfTheDomain()
        {
            supervisors.Should().HaveCount(6);
            leaves.Should().BeEquivalentTo(FunctionToolAgentToolNames.All.Keys);
            leaves.Should().OnlyContain(leaf => Delegates(leaf).Count == 0);
        }

        [Fact]
        public void TheDomainDelegatesToItsSupervisorsAndEveryLeafHasExactlyOne()
        {
            Delegates(Domain).Should().BeEquivalentTo(supervisors);
            supervisors.SelectMany(Delegates).Should().BeEquivalentTo(leaves);
        }

        [Fact]
        public void EveryAgentAsksOnlyForAskJoobyAccess()
        {
            foreach (var agentType in agents)
            {
                var definition = AgentDefinitions.All[agentType];

                definition.RequiredPermissions.Should().Equal([AskJoobyPermissions.Access], agentType);
                definition.RequiresLandlord.Should().BeFalse(agentType);
                definition.RequiresPreservationSnapshot.Should().BeFalse(agentType);
            }
        }

        [Fact]
        public void EveryLeafIsWithinThreeHopsOfTheRoot()
        {
            var secondHop = AgentDefinitions.All["general"].AllowedDelegates!
                .SelectMany(d => AgentDefinitions.All[d].AllowedDelegates ?? []).ToList();
            var thirdHop = secondHop.SelectMany(d => AgentDefinitions.All[d].AllowedDelegates ?? []).ToList();

            thirdHop.Should().Contain(leaves);
        }

        [Fact]
        public void OnlyTheLeavesCarryTheExactToolsNote()
        {
            const string opening = "The operations you hold are exact, pure functions over values you supply";

            AgentDefinitions.All.Where(p => p.Value.Instructions.Contains(opening, StringComparison.Ordinal))
                .Select(p => p.Key).Should().BeEquivalentTo(leaves);
        }

        [Fact]
        public void EverySummaryStatesTheNumberOfOperationsActuallyBound()
        {
            foreach (var leaf in leaves)
            {
                AgentDefinitions.All[leaf].DelegationSummary.Should()
                    .Contain($"{FunctionToolAgentToolNames.All[leaf].Count} operations it can carry out directly",
                        leaf);
            }

            foreach (var supervisor in supervisors)
            {
                var count = Delegates(supervisor).Sum(leaf => FunctionToolAgentToolNames.All[leaf].Count);

                AgentDefinitions.All[supervisor].DelegationSummary.Should()
                    .Contain($"{count} operations across {Delegates(supervisor).Count} specialists", supervisor);
            }

            AgentDefinitions.All[Domain].DelegationSummary.Should()
                .Contain($"{FunctionToolAgentToolNames.All.Sum(p => p.Value.Count)} operations through 6 specialists");
        }

        [Fact]
        public void DisplayNamesStayUnique()
        {
            AgentDefinitions.All.Values.Select(d => d.DisplayName).Where(n => n is not null)
                .Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheRootAndTheRouterBothKnowTheDomain()
        {
            AgentDefinitions.All["general"].AllowedDelegates.Should().Contain(Domain);
            GeneralPrompt.Text.Should().Contain(Domain);

            var rule = RoutingRules.All.Should().ContainSingle(r => r.AgentType == Domain).Subject;

            rule.Exemplars.Should().NotBeEmpty();
            rule.Description.Should().Contain("NOT");
        }

        [Fact]
        public void NoAgentOfTheDomainHoldsAToolThatNeedsASnapshot()
        {
            var bound = FunctionToolAgentToolNames.All.ToDictionary(
                p => p.Key, p => FunctionToolBinder.Bind(p.Value));

            bound.Values.SelectMany(t => t).Should().OnlyContain(t => !t.RequiresSnapshot);

            AgentDefinitions.CountAvailableTools(_ => true, true, true, bound).Should()
                .BeGreaterThan(AgentDefinitions.CountAvailableTools(_ => true, true, true)
                    + FunctionToolAgentToolNames.All.Sum(p => p.Value.Count) - 1);
        }
    }
}