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
    [Description("The size and upkeep of one table, from the database catalogue.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsTableStatisticsDto
    {
        [Description("The name of the table.")]
        [Key(0)]
        public string TableName { get; set; } = string.Empty;

        [Description("The estimated number of rows, not counted.")]
        [Key(1)]
        public double EstimatedRows { get; set; }

        [Description("The size of the table without its indexes, in bytes.")]
        [Key(2)]
        public long TableSizeBytes { get; set; }

        [Description("The size of the table with its indexes, in bytes.")]
        [Key(3)]
        public long TotalSizeBytes { get; set; }

        [Description("The share of rows that are dead and await vacuum, from 0 to 1.")]
        [Key(4)]
        public double DeadTupleRatio { get; set; }

        [Description("When the table was last vacuumed, in UTC.")]
        [Key(5)]
        public DateTime? LastVacuumDate { get; set; }

        [Description("When the statistics of the table were last gathered, in UTC.")]
        [Key(6)]
        public DateTime? LastAnalyseDate { get; set; }
    }
}