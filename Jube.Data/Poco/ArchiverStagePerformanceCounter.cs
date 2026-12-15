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
        "Timing for each stage of the archiver background task on one engine instance, aggregated into a count, a total and a minimum and maximum in microseconds per sampling period. StageId names the stage.")]
    [PrimaryKeyConstraint("PK_ArchiverStagePerformanceCounter")]
    [TableIndex("IX_ArchiverStagePerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ArchiverStagePerformanceCounter_EntityAnalysisModelGuid", ["EntityAnalysisModelGuid"])]
    [TableIndex("IX_ArchiverStagePerformanceCounter_StageId", ["StageId"])]
    public class ArchiverStagePerformanceCounter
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
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Stage of the archiver pipeline the counter or warning belongs to. 1=Build archive JSON, 2=Case creation dispatch, 3=RDBMS archive write, 4=Bulk copy archive buffer.")]
        [Key(2)]
        public int? StageId { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? TotalMicroseconds { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? MinMicroseconds { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? MaxMicroseconds { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? InvokeCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string Instance { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(9)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}