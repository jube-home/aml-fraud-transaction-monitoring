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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

using System.ComponentModel;
using MessagePack;

namespace Jube.Dto.AskJoobyConversation
{
    [Description("A file attached to, or produced by, one message of a conversation.")]
    [MessagePackObject]
    public class AskJoobyMessageAttachmentDto
    {
        [Description("The file's Id.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The file's name.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("What to draw it as: Text or Pdf for an uploaded document, Image for an uploaded image, " +
                     "Export for a file Jooby produced.")]
        [Key(2)]
        public string Kind { get; set; } = "Text";
    }
}