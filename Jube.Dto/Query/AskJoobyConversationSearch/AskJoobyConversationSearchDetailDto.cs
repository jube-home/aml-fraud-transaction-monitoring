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

        [Description("Everything said and done in the conversation, oldest first, in the shape the chat replays.")]
        [Key(1)]
        public List<AskJoobyConversationEntryDto> Entries { get; set; } = [];
    }
}