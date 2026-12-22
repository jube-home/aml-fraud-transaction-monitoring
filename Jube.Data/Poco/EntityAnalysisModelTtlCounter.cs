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
        "A time to live counter: a count of occurrences of a data value over a rolling interval, maintained incrementally rather than queried, which is what lets velocity rules run at invocation speed.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelTtlCounter")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelTtlCounter_EntityAnalysisModelId_EntityAn", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelTtlCounter_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelTtlCounter_EntityAnalysisModelId_Deleted", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelTtlCounter_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelTtlCounter_ImportId", ["ImportId"])]
    public class EntityAnalysisModelTtlCounter
    {
        [Column("Id", Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column("CreatedDate", Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? Version { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string DeletedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string TtlCounterInterval { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? TtlCounterValue { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(13)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(14)]
        public byte? ReportTable { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string TtlCounterDataName { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? OnlineAggregation { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(17)]
        public byte? EnableLiveForever { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(18)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 19)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(19)]
        public Guid Guid { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? ImportId { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(21)]
        public byte? EnableSum { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string ResolutionInterval { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string TtlCounterDataValue { get; set; }

        [Column(Order = 26)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Ttl Counter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(24)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}