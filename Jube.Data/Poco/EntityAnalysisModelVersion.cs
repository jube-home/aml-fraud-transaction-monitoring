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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Audit history for EntityAnalysisModel. On update the superseded EntityAnalysisModel row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelId points back at the live row. See EntityAnalysisModel for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelVersion_EntityAnalysisModelId_EntityAnaly", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    public class EntityAnalysisModelVersion
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid Guid { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string EntryXPath { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string ReferenceDateXPath { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(12)]
        public byte? Active { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(13)]
        public byte? Locked { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(14)]
        public byte? Deleted { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string EntryName { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string ReferenceDateName { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? CacheFetchLimit { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Where the transaction's reference date comes from. 1=Body, read from the payload at ReferenceDateXPath; 3=Now, the time of invocation, in which case ReferenceDateXPath is not used.")]
        [Key(19)]
        public byte? ReferenceDatePayloadLocationTypeId { get; set; }

        [Column(Order = 21)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(20)]
        public double? MaxResponseElevation { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public char? MaxResponseElevationInterval { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? MaxResponseElevationValue { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? MaxResponseElevationThreshold { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(24)]
        public char? MaxActivationWatcherInterval { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(25)]
        public int? MaxActivationWatcherValue { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [Nullable]
        [Key(26)]
        public int? MaxActivationWatcherThreshold { get; set; }

        [Column(Order = 28)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(27)]
        public double? ActivationWatcherSample { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(28)]
        public byte? EnableCache { get; set; }

        [Column(Order = 31)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(29)]
        public byte? EnableTtlCounter { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(30)]
        public byte? EnableSanctionCache { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(31)]
        public byte? EnableRdbmsArchive { get; set; }

        [Column(Order = 34)]
        [ColumnType("integer")]
        [Nullable]
        [Key(32)]
        public int? Version { get; set; }

        [Column(Order = 37)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(33)]
        public byte? EnableImplicitAsync { get; set; }

        [Column(Order = 38)]
        [ColumnType("integer")]
        [Nullable]
        [Key(34)]
        public int? ImplicitAsyncTimeoutMilliseconds { get; set; }

        [Column(Order = 39)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(35)]
        public byte? EnableTrace { get; set; }

        [Column(Order = 44)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(36)]
        public byte? EnableLogsInfo { get; set; }

        [Column(Order = 40)]
        [ColumnType("integer")]
        [Nullable]
        [Key(37)]
        public int? LogsWarnThresholdMilliseconds { get; set; }

        [Column(Order = 41)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(38)]
        public byte? EnableLogsInResponse { get; set; }

        [Column(Order = 42)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(39)]
        public byte? EnableSampling { get; set; }

        [Column(Order = 43)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(40)]
        public double? SamplePercentage { get; set; }

        [Column(Order = 45)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(41)]
        public byte? EnableLogsWarnThreshold { get; set; }

        [Column(Order = 46)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(42)]
        public byte? EnableLogs { get; set; }

        [Column(Order = 47)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The EnablePayloadJObject switch of the earlier version of the model.")]
        [Key(43)]
        public byte? EnablePayloadJObject { get; set; }

        [Column(Order = 48)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.")]
        [Key(44)]
        public string Description { get; set; }

        [Column(Order = 49)]
        [ColumnType("text")]
        [Nullable]
        [Key(45)]
        public char? CacheTtlInterval { get; set; }

        [Column(Order = 50)]
        [ColumnType("integer")]
        [Nullable]
        [Key(46)]
        public int? CacheTtlIntervalValue { get; set; }

        [Column(Order = 35)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(48)]
        public byte? EnableActivationWatcher { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(49)]
        public byte? EnableResponseElevationLimit { get; set; }

        [Column(Order = 52)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The payload format of the earlier version of the model.")]
        [Key(50)]
        public byte? EntryPayloadLocationTypeId { get; set; }

        [Column(Order = 53)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The approval requirement the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.")]
        [Key(51)]
        public string ApprovalRequirements { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 29)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? PromoteActivationArchive { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 51)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? EnableActivationArchive { get; set; }
    }
}