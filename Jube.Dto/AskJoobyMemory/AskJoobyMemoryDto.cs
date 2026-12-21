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

namespace Jube.Dto.AskJoobyMemory
{
    [Description("A single remembered fact, returned from a Recall search.")]
    [MessagePackObject]
    public class AskJoobyMemoryDto
    {
        [Description("Numeric identifier of the memory.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("\"User\" -- private to whoever remembered it. \"System\" -- shared tenant-wide.")]
        [Key(1)]
        public string? Scope { get; set; }

        [Description("User who asked for the fact to be remembered.")]
        [Key(2)]
        public string? CreatedUser { get; set; }

        [Description("The remembered fact, as it was stored.")]
        [Key(3)]
        public string? Content { get; set; }

        [Description("Relevance of the memory to the recall search, higher meaning closer.")]
        [Key(4)]
        public double Score { get; set; }
    }
}