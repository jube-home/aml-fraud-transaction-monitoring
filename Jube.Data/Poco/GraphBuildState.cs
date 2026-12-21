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
    [TableComment("Watermark and counters of the edge build, one row per edge definition per tenant.")]
    [PrimaryKeyConstraint("GraphBuildState_pkey")]
    [TableIndex("IX_GraphBuildState_Def", ["TenantRegistryId", "GraphRegistryEdgeGuid"], Unique = true)]
    public class GraphBuildState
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
        [NotNull]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Guid of the edge definition the build state is for, matching GraphRegistryEdge.Guid.")]
        [Key(2)]
        public Guid GraphRegistryEdgeGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The highest ArchiveKey.Id fully processed for this definition.")]
        [Key(3)]
        public long LastArchiveKeyId { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of nodes the build has written for the definition since its state was last reset.")]
        [Key(4)]
        public long Nodes { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of edges the build has written for the definition since its state was last reset.")]
        [Key(5)]
        public long Edges { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Number of edge events the build has written for the definition since its state was last reset.")]
        [Key(6)]
        public long Events { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the edge build last ran for the definition (UTC).")]
        [Key(7)]
        public DateTime? LastRunDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How long the last batch of the edge build took, in milliseconds.")]
        [Key(8)]
        public int? LastBatchMilliseconds { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("As GraphBuildStateKind: 1 Idle, 2 Running, 3 Failed, 4 WaitingForIndex.")]
        [Key(9)]
        public byte StateId { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The failure of the last run, when StateId is 3. Null otherwise.")]
        [Key(10)]
        public string Error { get; set; }
    }
}