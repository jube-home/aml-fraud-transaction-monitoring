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
    [Description("A file to attach to an Ask Jooby conversation, carried in one serialised body.")]
    [MessagePackObject]
    public class AskJoobyFileUploadRequestDto
    {
        [Description("The original name of the file; sanitised before it is stored. Its extension must agree with " +
                     "the content.")]
        [Key(0)]
        public string? FileName { get; set; }

        [Description("The media type the client declared for the file. Informational only: the type stored and " +
                     "served is read from the content.")]
        [Key(1)]
        public string? ContentType { get; set; }

        [Description("The raw bytes of the file: base64 text in a JSON body, a binary value in MessagePack.")]
        [Key(2)]
        public byte[]? Content { get; set; }
    }
}
