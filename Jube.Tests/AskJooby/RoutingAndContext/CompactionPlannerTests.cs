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

using Jube.Service.AskJoobyConversation;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.AskJooby.RoutingAndContext
{
    [Trait("Category", "Unit")]
    public sealed class CompactionPlannerTests
    {
        private static List<AskJoobyMessage> Conversation(int count)
        {
            return
            [
                .. Enumerable.Range(1, count).Select(i => new AskJoobyMessage
                {
                    Id = i,
                    RoleId = i % 2 == 1 ? (byte)AskJoobyMessageRole.User : (byte)AskJoobyMessageRole.Assistant,
                    Content = i % 2 == 1 ? $"ask {i}" : $"reply {i}"
                })
            ];
        }

        [Fact]
        public void BelowBothTriggersNothingIsPlanned()
        {
            CompactionPlanner.Plan(Conversation(40), 6, 60, 80000).Should().BeNull();
        }

        [Fact]
        public void TheMessageTriggerFoldsEverythingExceptTheKeptTail()
        {
            var plan = CompactionPlanner.Plan(Conversation(70), 6, 60, 80000);

            plan.Should().NotBeNull();
            plan!.MessageCount.Should().Be(64);
            plan.KeptCount.Should().Be(6);
            plan.AnchorMessageId.Should().Be(64);
            plan.Transcript.Should().Contain("User: ask 1").And.Contain("Assistant: reply 64");
            plan.Transcript.Should().NotContain("ask 65").And.NotContain("reply 70");
            plan.LastAsk.Should().Be("ask 69");
        }

        [Fact]
        public void TheCharacterTriggerAlsoFires()
        {
            var messages = Conversation(10);
            messages[0].Content = new string('x', 90000);

            CompactionPlanner.Plan(messages, 6, 60, 80000)!.MessageCount.Should().Be(4);
        }

        [Fact]
        public void WhenEverythingIsKeptThereIsNothingToFoldAndNothingIsPlanned()
        {
            CompactionPlanner.Plan(Conversation(70), 70, 60, 80000).Should().BeNull();
            CompactionPlanner.Plan(Conversation(70), 100, 60, 80000).Should().BeNull();
        }

        [Fact]
        public void AnEarlierSummaryIsCarriedIntoTheNextOneAndTheKeptTailIsNotRefolded()
        {
            var messages = Conversation(70);

            messages.Add(new AskJoobyMessage
            {
                Id = 71, RoleId = (byte)AskJoobyMessageRole.System, Content = "the first summary", IsCompact = true,
                CompactedToAskJoobyMessageId = 64
            });

            var plan = CompactionPlanner.Plan(messages, 2, 5, 80000);

            plan.Should().NotBeNull();
            plan!.Transcript.Should().StartWith("Earlier summary: the first summary");
            plan.Transcript.Should().Contain("User: ask 65").And.Contain("Assistant: reply 66");
            plan.Transcript.Should().NotContain("ask 1\n").And.NotContain("reply 70");
            plan.MessageCount.Should().Be(4);
            plan.KeptCount.Should().Be(2);
            plan.AnchorMessageId.Should().Be(68);
        }

        [Fact]
        public void AKeptCountOfZeroFoldsTheLot()
        {
            var plan = CompactionPlanner.Plan(Conversation(70), 0, 60, 80000);

            plan!.MessageCount.Should().Be(70);
            plan.KeptCount.Should().Be(0);
        }
    }
}