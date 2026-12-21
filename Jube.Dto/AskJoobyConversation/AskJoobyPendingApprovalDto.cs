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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.AskJoobyConversation
{
    [Description(
        "A change Jooby asked to make in a conversation that is held back until the user approves or declines it.")]
    [MessagePackObject]
    public class AskJoobyPendingApprovalDto
    {
        [Description("The approval's id, as streamed in the Approval item, to be passed back when it is decided.")]
        [Key(0)]
        public string Id { get; set; } = string.Empty;

        [Description("The name of the tool that would make the change.")]
        [Key(1)]
        public string ToolName { get; set; } = string.Empty;

        [Description("The exact arguments the tool would be called with, as JSON.")]
        [Key(2)]
        public string ArgumentsJson { get; set; } = string.Empty;

        [Description("A sentence telling the user what is waiting for their decision.")]
        [Key(3)]
        public string Summary { get; set; } = string.Empty;
    }
}