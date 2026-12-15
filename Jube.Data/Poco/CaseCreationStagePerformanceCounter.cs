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
        "Timing for each stage of case creation on one instance, aggregated per sampling period. StageId names the stage.")]
    [PrimaryKeyConstraint("PK_CaseCreationStagePerformanceCounter")]
    [TableIndex("IX_CaseCreationStagePerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_CaseCreationStagePerformanceCounter_StageId", ["StageId"])]
    public class CaseCreationStagePerformanceCounter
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
        [ColumnComment(
            "Stage of case creation the counter or warning belongs to. 1=Existing case priority lookup, 2=Workflow status lookup and persist, 3=Notification, 4=HTTP endpoint.")]
        [Key(1)]
        public int? StageId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(2)]
        public long? TotalMicroseconds { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? MinMicroseconds { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? MaxMicroseconds { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? InvokeCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(7)]
        public string Instance { get; set; }
    }
}