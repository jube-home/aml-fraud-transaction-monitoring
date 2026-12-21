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
    [Description(
        "The Archive Keys record of one flagged field: whether the keys of the field have been built for the transactions archived before it was flagged, how far the build has got, and what the last build found.")]
    [MessagePackObject]
    public class ArchiveKeyReindexDto
    {
        [Description("The identity of the record.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The guid of the model the field belongs to.")]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Description("The name of the model the field belongs to.")]
        [Key(2)]
        public string EntityAnalysisModelName { get; set; } = string.Empty;

        [Description("The name of the tenant the model belongs to.")]
        [Key(3)]
        public string TenantName { get; set; } = string.Empty;

        [Description(
            "The kind of field: 1 Entry key, 6 Request XPath, 7 Inline script, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.")]
        [Key(4)]
        public int SourceKindId { get; set; }

        [Description("The guid of the field of that kind.")]
        [Key(5)]
        public Guid SourceGuid { get; set; }

        [Description("The name of the field, which is the key written to the Archive Keys.")]
        [Key(6)]
        public string Key { get; set; } = string.Empty;

        [Description(
            "The status of the record: 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired.")]
        [Key(7)]
        public int StatusId { get; set; }

        [Description("A plain sentence for the status, including the percentage while it is being built.")]
        [Key(8)]
        public string StatusPhrase { get; set; } = string.Empty;

        [Description("What queued the build: 1 Flag approved, 2 Manual, 3 Definition changed, 4 Upgrade.")]
        [Key(9)]
        public int RequestKindId { get; set; }

        [Description("When the build was last queued, in UTC.")]
        [Key(10)]
        public DateTime RequestedDate { get; set; }

        [Description("Who or what queued the build.")]
        [Key(11)]
        public string RequestedUser { get; set; } = string.Empty;

        [Description("When a pending build becomes eligible to start, in UTC.")]
        [Key(12)]
        public DateTime? EligibleDate { get; set; }

        [Description("When the last build started, in UTC.")]
        [Key(13)]
        public DateTime? StartedDate { get; set; }

        [Description("When the last build completed, in UTC.")]
        [Key(14)]
        public DateTime? CompletedDate { get; set; }

        [Description("When a running build last reported progress, in UTC.")]
        [Key(15)]
        public DateTime? HeartbeatDate { get; set; }

        [Description(
            "True when the status is Running but no node currently holds the build, so it will be picked up again from where it stopped. It is not dead.")]
        [Key(16)]
        public bool Continuing { get; set; }

        [Description("How many builds have been started for this field.")]
        [Key(17)]
        public int RunCount { get; set; }

        [Description("The database error code of a failed build, never its text.")]
        [Key(18)]
        public string? ErrorCode { get; set; }

        [Description("A plain sentence for why a build failed.")]
        [Key(19)]
        public string? ErrorMessage { get; set; }

        [Description("The highest archived record the build reads up to.")]
        [Key(20)]
        public long HighWaterMarkId { get; set; }

        [Description("The last archived record the build has read.")]
        [Key(21)]
        public long LastArchiveId { get; set; }

        [Description(
            "How far the build has got, from 0 to 100: the last archived record read over the highest to read.")]
        [Key(22)]
        public double Percent { get; set; }

        [Description("How many archived records the last build read for the model.")]
        [Key(23)]
        public long Scanned { get; set; }

        [Description("How many of those carried a value for the field.")]
        [Key(24)]
        public long WithValue { get; set; }

        [Description("How many keys the last build added.")]
        [Key(25)]
        public long Inserted { get; set; }

        [Description("How many keys the last build corrected.")]
        [Key(26)]
        public long Updated { get; set; }

        [Description("How many values could not be read as the type of the field and were skipped.")]
        [Key(27)]
        public long CastFailed { get; set; }

        [Description("How many keys the closing sample check compared against the archived record.")]
        [Key(28)]
        public int SampleCompared { get; set; }

        [Description("How many of the sampled keys differed from the archived record.")]
        [Key(29)]
        public int SampleMismatched { get; set; }
    }
}