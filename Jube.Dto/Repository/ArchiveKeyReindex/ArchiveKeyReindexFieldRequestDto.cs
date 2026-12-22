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

namespace Jube.Dto.Repository.ArchiveKeyReindex
{
    [Description("Identifies one field for the Archive Keys status line: its kind and its guid.")]
    [MessagePackObject]
    public class ArchiveKeyReindexFieldRequestDto
    {
        [Description(
            "The kind of field: 1 Entry key, 6 Request XPath, 7 Inline script, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.")]
        [Key(0)]
        public int SourceKindId { get; set; }

        [Description("The guid of the field of that kind.")]
        [Key(1)]
        public Guid SourceGuid { get; set; }
    }
}