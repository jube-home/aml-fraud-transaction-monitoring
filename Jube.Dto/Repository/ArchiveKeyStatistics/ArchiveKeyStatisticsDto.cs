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
    [Description(
        "The state of the Archive Keys across the platform, read from the database catalogue without reading the keys themselves: table and index sizes, findings, an estimate of the keys per name and the exact counts of the last build of each field. Landlord only.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsDto
    {
        [Description("When the statistics were read, in UTC.")]
        [Key(0)]
        public DateTime ReadDate { get; set; }

        [Description("The Archive Keys table.")]
        [Key(1)]
        public ArchiveKeyStatisticsTableStatisticsDto? ArchiveKeyTable { get; set; }

        [Description("The archive table the keys are built from.")]
        [Key(2)]
        public ArchiveKeyStatisticsTableStatisticsDto? ArchiveTable { get; set; }

        [Description(
            "The estimated number of keys per archived transaction: the estimated rows of the Archive Keys over the estimated rows of the archive.")]
        [Key(3)]
        public double KeysPerArchivedTransaction { get; set; }

        [Description("The indexes on the Archive Keys table.")]
        [Key(4)]
        public List<ArchiveKeyStatisticsIndexStatisticsDto> Indexes { get; set; } = [];

        [Description(
            "What was found, most pressing first, each with a code, a severity, a sentence, what it means and what to do. Empty when nothing was found.")]
        [Key(5)]
        public List<ArchiveKeyStatisticsFindingDto> Findings { get; set; } = [];

        [Description(
            "The estimated rows for the most common key names across every tenant, from the database statistics, not counted.")]
        [Key(6)]
        public List<ArchiveKeyStatisticsKeyEstimateDto> KeyEstimates { get; set; } = [];

        [Description(
            "The exact counts the last build of each field stored, with the archived record and date they are true as of.")]
        [Key(7)]
        public List<ArchiveKeyStatisticsFieldCountersDto> Fields { get; set; } = [];
    }
}