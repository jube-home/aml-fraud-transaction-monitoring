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
        "One row per archiver stage that ran slower than its warning threshold, naming the model, the entry and the stage, with how long it took. Written only when the threshold is breached, so an empty table means the archiver is keeping up.")]
    [PrimaryKeyConstraint("PK_ArchiverWarning")]
    [TableIndex("IX_ArchiverWarning_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ArchiverWarning_EntityAnalysisModelGuid", ["EntityAnalysisModelGuid"])]
    [TableIndex("IX_ArchiverWarning_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_ArchiverWarning_StageId", ["StageId"])]
    public class ArchiverWarning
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string EntityAnalysisModelName { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid? EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Stage of the archiver pipeline the counter or warning belongs to. 1=Build archive JSON, 2=Case creation dispatch, 3=RDBMS archive write, 4=Bulk copy archive buffer.")]
        [Key(5)]
        public int? StageId { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? DurationMicroseconds { get; set; }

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