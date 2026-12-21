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
    [Description("The exact counts the last build of one field stored.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsFieldCountersDto
    {
        [Description("The identity of the record.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The name of the tenant.")]
        [Key(1)]
        public string TenantName { get; set; } = string.Empty;

        [Description("The name of the model.")]
        [Key(2)]
        public string EntityAnalysisModelName { get; set; } = string.Empty;

        [Description("The name of the field.")]
        [Key(3)]
        public string Key { get; set; } = string.Empty;

        [Description(
            "The status of the record: 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired.")]
        [Key(4)]
        public int StatusId { get; set; }

        [Description("The highest archived record the build read up to.")]
        [Key(5)]
        public long HighWaterMarkId { get; set; }

        [Description("When the build completed, in UTC.")]
        [Key(6)]
        public DateTime? CompletedDate { get; set; }

        [Description("How many archived records were read for the model.")]
        [Key(7)]
        public long Scanned { get; set; }

        [Description("How many carried a value for the field.")]
        [Key(8)]
        public long WithValue { get; set; }

        [Description("How many keys were added.")]
        [Key(9)]
        public long Inserted { get; set; }

        [Description("How many keys were corrected.")]
        [Key(10)]
        public long Updated { get; set; }

        [Description("How many values could not be read as the type of the field.")]
        [Key(11)]
        public long CastFailed { get; set; }

        [Description("How many keys the sample check compared.")]
        [Key(12)]
        public int SampleCompared { get; set; }

        [Description("How many of them differed from the archived record.")]
        [Key(13)]
        public int SampleMismatched { get; set; }
    }
}