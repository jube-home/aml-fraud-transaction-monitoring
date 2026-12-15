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
        "One aggregate edge per edge definition, from node and to node: the count, amounts, first and last seen and the recency-decayed weight terms, maintained incrementally by the edge build. See docs/Frontend/GraphNetworkAnalysisDesign.md section 4.3 for the weight.")]
    [PrimaryKeyConstraint("GraphEdge_pkey")]
    [ForeignKeyConstraint("GraphEdge_FromNodeId_fkey", ["FromNodeId"], "GraphNode", ["Id"])]
    [ForeignKeyConstraint("GraphEdge_ToNodeId_fkey", ["ToNodeId"], "GraphNode", ["Id"])]
    [TableIndex("IX_GraphEdge_Def_From_To", ["TenantRegistryId", "GraphRegistryEdgeGuid", "FromNodeId", "ToNodeId"],
        Unique = true)]
    [TableIndex("IX_GraphEdge_From", ["TenantRegistryId", "FromNodeId", "KindId", "LastSeen"],
        Include = ["ToNodeId", "Weight", "Count", "AmountSum", "ToHub", "GraphRegistryEdgeGuid", "Restricted"])]
    [TableIndex("IX_GraphEdge_FromNodeId", ["FromNodeId"])]
    [TableIndex("IX_GraphEdge_From_NoHub", ["TenantRegistryId", "FromNodeId", "Weight DESC"],
        Include = ["ToNodeId", "KindId", "LastSeen"], Predicate = "\"ToHub\" = 0")]
    [TableIndex("IX_GraphEdge_To", ["TenantRegistryId", "ToNodeId", "KindId", "LastSeen"],
        Include = ["FromNodeId", "Weight", "Count", "AmountSum", "FromHub", "GraphRegistryEdgeGuid", "Restricted"])]
    [TableIndex("IX_GraphEdge_ToNodeId", ["ToNodeId"])]
    [TableIndex("IX_GraphEdge_To_NoHub", ["TenantRegistryId", "ToNodeId", "Weight DESC"],
        Include = ["FromNodeId", "KindId", "LastSeen"], Predicate = "\"FromHub\" = 0")]
    public class GraphEdge
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The GraphRegistryEdge definition that derived this edge.")]
        [Key(2)]
        public Guid GraphRegistryEdgeGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Edge kind copied from the definition, as GraphEdgeKind.")]
        [Key(3)]
        public byte KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The node the edge leaves, matching GraphNode.Id.")]
        [Key(4)]
        public long FromNodeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The node the edge arrives at, matching GraphNode.Id.")]
        [Key(5)]
        public long ToNodeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Archived transactions behind the edge.")]
        [Key(6)]
        public int Count { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Sum of the amount key over those transactions, for money flow.")]
        [Key(7)]
        public double AmountSum { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("The earliest transaction behind the edge (UTC).")]
        [Key(8)]
        public DateTime FirstSeen { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("The latest transaction behind the edge (UTC).")]
        [Key(9)]
        public DateTime LastSeen { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment(
            "Sum over events of 2 to the power of minus (DecayedAt minus event time in days) over the half-life, as of DecayedAt.")]
        [Key(10)]
        public double DecayedCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("The same decayed sum of ln(1 + amount / reference amount), as of DecayedAt.")]
        [Key(11)]
        public double DecayedAmount { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "The instant the decayed terms are stated at; readers bring them to now with one multiplication.")]
        [Key(12)]
        public DateTime DecayedAt { get; set; }

        [Column(Order = 14)]
        [ColumnType("real")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "1 / ln(2 + k) for an identity edge through an identifier shared by k entities; 1 for money flow.")]
        [Key(13)]
        public float Specificity { get; set; }

        [Column(Order = 15)]
        [ColumnType("real")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("1 for exact identifiers; the match posterior for resolution edges.")]
        [Key(14)]
        public float Confidence { get; set; }

        [Column(Order = 16)]
        [ColumnType("real")]
        [NotNull]
        [ColumnComment(
            "KindPrior times Confidence times Specificity times (1 + ln(1 + DecayedCount)) times (1 + DecayedAmount).")]
        [Key(15)]
        public float Weight { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Denormalised GraphNode.Hub of the from node, so traversal can exclude hubs from the index alone.")]
        [Key(16)]
        public byte FromHub { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Denormalised GraphNode.Hub of the to node.")]
        [Key(17)]
        public byte ToHub { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Copied from the definition: 1 when visible only to roles granted on the registry.")]
        [Key(18)]
        public byte Restricted { get; set; }
    }
}