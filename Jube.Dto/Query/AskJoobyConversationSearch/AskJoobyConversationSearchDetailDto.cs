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

using System.ComponentModel;
using Jube.Dto.AskJoobyConversation;
using Jube.Dto.Query.AskJoobyRunMonitor;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyConversationSearch
{
    [MessagePackObject]
    public class AskJoobyConversationSearchDetailDto
    {
        [Description("The conversation as the search lists it.")]
        [Key(0)]
        public AskJoobyConversationSearchRowDto Summary { get; set; } = new();

        [Description(
            "Everything said and done in the conversation, oldest first, in the shape the chat replays. Empty for a caller who may not read conversations.")]
        [Key(1)]
        public List<AskJoobyConversationEntryDto> Entries { get; set; } = [];

        [Description("True when the caller may read what was said: titles, transcripts, files and downloads.")]
        [Key(2)]
        public bool CanReadTranscript { get; set; }

        [Description("True when the caller may read the turns: their state, cost, health and steps.")]
        [Key(3)]
        public bool CanReadTurns { get; set; }

        [Description("True when the caller may read whole payloads and stop or steer a running turn.")]
        [Key(4)]
        public bool CanControl { get; set; }

        [Description(
            "The turns of the conversation, oldest first, each with its state, cost and health. Empty for a caller who may not read runs. When the conversation has more turns than the service returns at once, these are the latest.")]
        [Key(5)]
        public List<AskJoobyRunMonitorRowDto> Turns { get; set; } = [];
    }
}