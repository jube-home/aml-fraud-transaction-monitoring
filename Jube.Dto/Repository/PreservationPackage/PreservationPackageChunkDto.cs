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

namespace Jube.Dto.Repository.PreservationPackage
{
    [Description("One piece of a package, uploaded or downloaded.")]
    [MessagePackObject]
    public class PreservationPackageChunkDto
    {
        [Description("The position of the piece, from 0.")]
        [Key(0)]
        public int Sequence { get; set; }

        [Description("The bytes of the piece: base64 text in a JSON body, a binary value in MessagePack.")]
        [Key(1)]
        public byte[]? Content { get; set; }

        [Description("The SHA-256 hash of the piece as lower case hexadecimal.")]
        [Key(2)]
        public string? Sha256 { get; set; }
    }
}
