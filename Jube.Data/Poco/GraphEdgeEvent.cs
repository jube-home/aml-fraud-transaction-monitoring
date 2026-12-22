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
        "One row per archived transaction that created or reinforced a GraphEdge: the evidence behind every edge, the source of flow tracing and playback, and the link from the picture to the Journal. Partitioned by month on OccurredDate.")]
    [TablePartitionedBy("RANGE (\"OccurredDate\")")]
    [TablePartition("GraphEdgeEventDefault", "DEFAULT")]
    [PrimaryKeyConstraint("GraphEdgeEvent_pkey")]
    [TableIndex("IX_GraphEdgeEvent_Edge_Time", ["GraphEdgeId", "OccurredDate"],
        Include = ["Amount", "ArchiveId", "Retracted"])]
    [TableIndex("IX_GraphEdgeEvent_Entry", ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_GraphEdgeEvent_Time", ["OccurredDate"], Method = "brin")]
    public class GraphEdgeEvent
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey(1)]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The edge the event created or reinforced, matching GraphEdge.Id.")]
        [Key(2)]
        public long GraphEdgeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The Archive row the event comes from.")]
        [Key(3)]
        public long ArchiveId { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The transaction entry guid, shared with Archive and ArchiveKey.")]
        [Key(4)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("ArchiveKey.Version the event was built from, so reprocessing can retract it.")]
        [Key(5)]
        public int? ArchiveKeyVersion { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The amount key value for money flow; null otherwise.")]
        [Key(6)]
        public double? Amount { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when reprocessing replaced the transaction's keys and this event no longer counts.")]
        [Key(7)]
        public byte Retracted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [PrimaryKey(0)]
        [ColumnComment("Archive.ReferenceDate when present, else CreatedDate (UTC).")]
        [Key(8)]
        public DateTime OccurredDate { get; set; }
    }
}