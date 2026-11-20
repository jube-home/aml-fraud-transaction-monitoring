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
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Routing.Models;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class RoutingDirectRulesTests
    {
        private static string? Route(string task)
        {
            return RoutingDirectRules.All.FirstOrDefault(rule => rule.Pattern.IsMatch(task))?.AgentType;
        }

        [Fact]
        public void EveryDirectRuleNamesAnAgentThatExistsAndIsNotInternal()
        {
            foreach (var rule in RoutingDirectRules.All)
            {
                AgentDefinitions.All.Should().ContainKey(rule.AgentType);
                AgentDefinitions.All[rule.AgentType].IsInternal.Should().BeFalse();
            }
        }

        [Theory]
        [InlineData("Is the process engine healthy and is anything stuck?", "process-observer")]
        [InlineData("Why is this process stuck?", "process-observer")]
        [InlineData("Are there dead letters on the outbox?", "process-observer")]
        [InlineData("Which processes can I start on PRC-CLOSE-2, and start the platform health review.", "process-operations")]
        [InlineData("What is the platform health review on SMK-CL-ALL-OPEN-01 waiting for?", "process-operations")]
        [InlineData("What is my next step across all my cases?", "process-operations")]
        [InlineData("Show me the running process instances for this case", "process-operations")]
        [InlineData("Create a process that sends every close for review by two people", "process-operations")]
        [InlineData("Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?", "process-operations")]
        [InlineData("Add a note to SMK-CL-ALL-OPEN-01 saying the customer was contacted", "case-lookup-and-notes")]
        [InlineData("Find case SMK-CL-ALL-DONE-01 and tell me where it stands.", "case-lookup-and-notes")]
        [InlineData("Show the checklist on SMK-CL-ALL-OPEN-01 and tick the first item that is done.", "case-checklists")]
        [InlineData("Walk me through the evidence on case SMK-CL-ALL-OPEN-01: what happened, what is similar?", "case-journal-and-events")]
        [InlineData("Which cases are stuck behind a lock, and can you take them off the analyst who is away?", "case-supervision")]
        [InlineData("Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub.", "case-network")]
        [InlineData("Is the engine keeping up, or are queues building?", "engine-queue-and-throughput-counters")]
        [InlineData("Replay the last hour of the activation watcher and tell me which rule fired most.", "activation-watcher-and-archive")]
        [InlineData("What dashboards do we have and what data does each draw on?", "visualisation-registry-inspector")]
        public void AnUnmistakableAskIsRoutedStraightToTheLeafThatHoldsItsTools(string task, string expected)
        {
            Route(task).Should().Be(expected);
        }

        [Theory]
        [InlineData("What is a process in the context of a transaction?")]
        [InlineData("How many transactions is the engine processing?")]
        [InlineData("Which rules fired overnight?")]
        [InlineData("Define a checklist template for the investigation")]
        [InlineData("Is the database healthy?")]
        [InlineData("Build a classifier from this data")]
        public void AnAskThatOnlyMentionsAnOrdinaryWordIsLeftToTheRouter(string task)
        {
            Route(task).Should().BeNull();
        }
    }
}
