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
        "Changes observed in the Patroni cluster, such as a leader change, with the previous and new value and the timeline it happened on.")]
    [PrimaryKeyConstraint("PK_PatroniClusterEvent")]
    [TableIndex("IX_PatroniClusterEvent_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_PatroniClusterEvent_EventTypeId", ["EventTypeId"])]
    [TableIndex("IX_PatroniClusterEvent_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniClusterEvent_NewValue_Trgm", ["(lower(\"NewValue\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniClusterEvent_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_PatroniClusterEvent_PreviousValue_Trgm", ["(lower(\"PreviousValue\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_PatroniClusterEvent_Reason_Trgm", ["(lower(\"Reason\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_PatroniClusterEvent_Scope_Trgm", ["(lower(\"Scope\")) gin_trgm_ops"], Method = "gin")]
    public class PatroniClusterEvent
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
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string Scope { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? EventTypeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string PreviousValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string NewValue { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(7)]
        public string Reason { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? TimelineId { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? LsnBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string Instance { get; set; }
    }
}