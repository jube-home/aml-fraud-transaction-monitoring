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
        "One kind of edge derived for a GraphRegistry: two report keys (ArchiveKey.Key names) that occur on the same archived transaction make an edge between their values. Everything else about the graph (nodes, weights, hubs, communities, features) is derived from these rows by the graph jobs.")]
    [PrimaryKeyConstraint("PK_GraphRegistryEdge")]
    [ForeignKeyConstraint("FK_GraphRegistryEdge_GraphRegistryId_GraphRegistry_Id", ["GraphRegistryId"], "GraphRegistry",
        ["Id"])]
    [TableIndex("IX_GraphRegistryEdge_GraphRegistryId_Deleted", ["GraphRegistryId", "Deleted"])]
    [TableIndex("IX_GraphRegistryEdge_Guid", ["Guid"])]
    public class GraphRegistryEdge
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
        [ColumnComment("The parent registry.")]
        [Key(1)]
        public int? GraphRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Globally unique identifier; derived GraphEdge rows carry it as GraphRegistryEdgeGuid.")]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Edge type as shown in the legend and the edge filter, such as Shares device or Pays. Unique within the registry.")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Kind of edge, as GraphEdgeKind: 1 Identity link (undirected, a key shares an identifier), 2 Money flow (directed, from pays to), 3 Ownership (directed), 4 Resolution (same entity, written by the resolver and never configured), 5 Case (the system In case edge, never configured).")]
        [Key(4)]
        public byte? KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The ArchiveKey.Key whose value is the from node, usually the account or customer key.")]
        [Key(5)]
        public string FromKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The ArchiveKey.Key whose value is the to node, such as a device id, an IP or a beneficiary account.")]
        [Key(6)]
        public string ToKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The node type the from value is stored under; null means FromKey. Lets a counterparty field such as ToAccountId land on the same node type as AccountId so chains connect.")]
        [Key(27)]
        public string FromNodeKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The node type the to value is stored under; null means ToKey.")]
        [Key(28)]
        public string ToNodeKey { get; set; }

        [Column(Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Lucide icon name drawn on the link in the graph and the legend; null draws a plain line.")]
        [Key(29)]
        public string IconName { get; set; }

        [Column(Order = 30)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Lucide icon name for the node type of the from node; null lets the graph choose one from the node key name.")]
        [Key(30)]
        public string FromNodeIcon { get; set; }

        [Column(Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Lucide icon name for the node type of the to node; null lets the graph choose one from the node key name.")]
        [Key(31)]
        public string ToNodeIcon { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "For money flow, the ArchiveKey.Key holding the amount; the field must itself be flagged Report Table on the model.")]
        [Key(7)]
        public string AmountKey { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from HalfLifeInterval and HalfLifeValue on every write; kept for queries. Half-life in days of the recency decay applied to the edge weight.")]
        [Key(8)]
        public int? HalfLifeDays { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Prior strength of this edge type in weights and propagation, 0 to 1.")]
        [Key(9)]
        public double? KindPrior { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Distinct from-nodes above which a to-node is a hub; null means the 99.9th percentile of the degree distribution, recomputed hourly.")]
        [Key(10)]
        public int? HubThreshold { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Money flow below this amount is not an edge.")]
        [Key(11)]
        public double? MinimumAmount { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 when the link is hard evidence of the same controller (national id, card, bank account, phone) and collapses into one resolved entity; 0 for a soft link (device, IP, address) that stays a weighted edge.")]
        [Key(12)]
        public byte? Hard { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the edge is visible only to roles granted on the registry.")]
        [Key(13)]
        public byte? Restricted { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when edges of this kind are built and shown.")]
        [Key(14)]
        public byte? Active { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the row is read-only.")]
        [Key(15)]
        public byte? Locked { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string CreatedUser { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(18)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string UpdatedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(20)]
        public byte? Deleted { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string DeletedUser { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? Version { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? InheritedId { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(25)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "GraphRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(26)]
        public GraphRegistry GraphRegistry { get; set; }

        [Column(Order = 32)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Graph Registry Edge is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(32)]
        public string Description { get; set; }

        [Column(Order = 33)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The model whose transactions make this edge. Null means every model of the tenant that carries both fields: rows written before this column existed, and the system case edge.")]
        [Key(33)]
        public Guid? EntityAnalysisModelGuid { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Unit of the half-life of the recency decay: d days, m months of 30 days, y years of 365 days. Read with HalfLifeValue.")]
        [Key(34)]
        public string HalfLifeInterval { get; set; }

        [Column(Order = 35)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many HalfLifeInterval units the half-life of the recency decay lasts. Null means 90 days.")]
        [Key(35)]
        public int? HalfLifeValue { get; set; }
    }
}