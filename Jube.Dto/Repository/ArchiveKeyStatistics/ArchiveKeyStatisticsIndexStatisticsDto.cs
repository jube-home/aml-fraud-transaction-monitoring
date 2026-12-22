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

namespace Jube.Dto.Repository.ArchiveKeyStatistics
{
    [Description("One index on the Archive Keys table.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsIndexStatisticsDto
    {
        [Description("The name of the index.")]
        [Key(0)]
        public string IndexName { get; set; } = string.Empty;

        [Description("The size of the index, in bytes.")]
        [Key(1)]
        public long IndexSizeBytes { get; set; }

        [Description("How many times the index has been scanned since the statistics were last reset.")]
        [Key(2)]
        public long IndexScans { get; set; }

        [Description("True when the index enforces uniqueness.")]
        [Key(3)]
        public bool IsUnique { get; set; }

        [Description("False when the index is invalid or still being built.")]
        [Key(4)]
        public bool IsValid { get; set; }

        [Description("The filter the index is limited to, when it is a filtered index.")]
        [Key(5)]
        public string? Predicate { get; set; }

        [Description("The definition of the index.")]
        [Key(6)]
        public string Definition { get; set; } = string.Empty;
    }
}