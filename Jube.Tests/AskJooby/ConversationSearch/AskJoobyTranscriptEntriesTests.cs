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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Xunit;

namespace Jube.Test.AskJooby.ConversationSearch
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyTranscriptEntriesTests
    {
        private static AskJoobyMessage Message(int id, int? runId, AskJoobyMessageRole role)
        {
            return new AskJoobyMessage
            {
                Id = id,
                AskJoobyRunId = runId,
                RoleId = (byte)role,
                EntryTypeId = AskJoobyMessageRepository.EntryTypeMessage,
                Content = "text"
            };
        }

        [Fact]
        public void StatisticsAndAttachmentsLandOnTheirOwnMessages()
        {
            List<AskJoobyMessage> messages =
            [
                Message(1, null, AskJoobyMessageRole.User),
                Message(2, 40, AskJoobyMessageRole.Assistant),
                Message(3, null, AskJoobyMessageRole.User)
            ];

            var attachments = AskJoobyTranscriptEntries.AttachmentsByMessageId(
            [
                new AskJoobyFile { Id = 7, AskJoobyMessageId = 1, Name = "a.csv" },
                new AskJoobyFile { Id = 8, AskJoobyMessageId = null, Name = "unsent.txt" },
                new AskJoobyFile { Id = 9, AskJoobyMessageId = 3 }
            ]);

            var entries = AskJoobyConversationMapper.ToEntryDto(messages,
                new Dictionary<int, RunStats> { [40] = new(100, 20, 1500, TotalCost: 0.5) }, attachments);

            AskJoobyTranscriptEntries.RootRunIds(messages).Should().Equal(40);
            entries[0].Attachments.Select(a => (a.Id, a.Name)).Should().Equal((7, "a.csv"));
            entries[0].InputTokens.Should().BeNull();
            entries[1].InputTokens.Should().Be(100);
            entries[1].OutputTokens.Should().Be(20);
            entries[1].DurationMs.Should().Be(1500);
            entries[1].TotalCost.Should().Be(0.5);
            entries[1].Attachments.Should().BeEmpty();
            entries[2].Attachments.Select(a => (a.Id, a.Name)).Should().Equal((9, "file"));
        }
    }
}
