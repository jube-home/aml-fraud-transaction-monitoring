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
    [Description("The body of a streamed AskJooby send-message request.")]
    [MessagePackObject]
    public class AskJoobySendMessageRequestDto
    {
        [Key(0)] public string Text { get; set; } = string.Empty;
        [Key(1)] public string PageContext { get; set; } = string.Empty;
        [Key(2)] public List<int> AttachmentFileIds { get; set; } = [];

        [Description("The Id of an earlier top level run that stopped before it finished, as given by the Resume " +
                     "item of its reply. Sent by the Continue action so the new run picks up that run's plan and " +
                     "evidence digest.")]
        [Key(3)]
        public int? ResumeFromRunId { get; set; }

        [Description("The Id of an approval the caller has just approved. The server adds the approved change's " +
                     "arguments to the message, so the browser never has to send them back.")]
        [Key(4)]
        public string? ApprovalId { get; set; }
    }
}