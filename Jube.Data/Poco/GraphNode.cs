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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A node of the tenant-wide graph: one row per (report key name, value) seen on any archived transaction that an active GraphRegistryEdge pairs. Carries the cached graph features the nightly jobs compute (degree, hubs, components, communities, centralities, distance to confirmed true positives, propagation score). Derived; never edited by hand.")]
    [PrimaryKeyConstraint("GraphNode_pkey")]
    [TableIndex("IX_GraphNode_Tenant_Community", ["TenantRegistryId", "CommunityId"],
        Predicate = "\"CommunityId\" IS NOT NULL")]
    [TableIndex("IX_GraphNode_Tenant_Component", ["TenantRegistryId", "ComponentId"],
        Predicate = "\"ComponentId\" IS NOT NULL")]
    [TableIndex("IX_GraphNode_Tenant_Hub", ["TenantRegistryId", "Key"], Predicate = "\"Hub\" = 1")]
    [TableIndex("IX_GraphNode_Tenant_Key_Value", ["TenantRegistryId", "Key", "Value"], Unique = true)]
    public class GraphNode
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
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The ArchiveKey.Key name, which is also the node type (AccountId, DeviceId, Ip).")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The key value as text, normalised from whichever typed ArchiveKey column was populated.")]
        [Key(3)]
        public string Value { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the node is above its edge definition's hub threshold (a public IP, a payroll account): traversal does not pass through it unless asked.")]
        [Key(4)]
        public byte Hub { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Tenant override of hub detection, as GraphHubOverride: 0 none, 1 never a hub, 2 always a hub.")]
        [Key(5)]
        public byte HubOverrideId { get; set; }

        [Column(Order = 7)]
        [ColumnType("uuid[]")]
        [Nullable]
        [ColumnComment("The GraphRegistryEdge guids under which the node was found to be a hub.")]
        [Key(6)]
        public Guid[] HubByEdgeGuids { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Distinct neighbours over all edge kinds.")]
        [Key(7)]
        public int Degree { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Distinct neighbours over money-flow edges.")]
        [Key(8)]
        public int DegreeMoney { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Distinct neighbours over identity-link edges.")]
        [Key(9)]
        public int DegreeIdentity { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many of the node's neighbours are hubs, kept because sitting behind a shared IP is itself a fact.")]
        [Key(10)]
        public int HubNeighbourCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The GraphNode this node resolves to after entity resolution; null when not merged.")]
        [Key(11)]
        public long? ResolvedEntityId { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Connected component the node belongs to (the lowest node id in it), from the nightly union-find.")]
        [Key(12)]
        public long? ComponentId { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Size of that component.")]
        [Key(13)]
        public int? ComponentSize { get; set; }

        [Column(Order = 15)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The GraphCommunity the node belongs to, from the nightly community detection.")]
        [Key(14)]
        public long? CommunityId { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("k-core number: the densest core the node survives in.")]
        [Key(15)]
        public int? CoreNumber { get; set; }

        [Column(Order = 17)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("PageRank on the hub-pruned tenant graph.")]
        [Key(16)]
        public double? PageRank { get; set; }

        [Column(Order = 18)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("HITS hub score.")]
        [Key(17)]
        public double? HubScore { get; set; }

        [Column(Order = 19)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("HITS authority score.")]
        [Key(18)]
        public double? AuthorityScore { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Local clustering coefficient: how many of the node's neighbours are themselves connected.")]
        [Key(19)]
        public double? ClusteringCoefficient { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Hop distance to the nearest case key whose case closed as Confirmed, capped at 4; null when none within the cap.")]
        [Key(20)]
        public short? DistanceToConfirmed { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Distinct confirmed case keys within one hop.")]
        [Key(21)]
        public int? ConfirmedWithin1 { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Distinct confirmed case keys within two hops.")]
        [Key(22)]
        public int? ConfirmedWithin2 { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Distinct confirmed case keys within three hops.")]
        [Key(23)]
        public int? ConfirmedWithin3 { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Hop distance to the nearest case key whose case closed as Not confirmed, the negative evidence.")]
        [Key(24)]
        public short? DistanceToNotConfirmed { get; set; }

        [Column(Order = 26)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Seed propagation score from confirmed and not-confirmed seeds; a score, not a probability.")]
        [Key(25)]
        public double? PropagationScore { get; set; }

        [Column(Order = 27)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "Vertex statistics as JSON: sum, mean, min, max, median, variance, skew and kurtosis of inbound and outbound amounts and inter-arrival times, round-amount share, pass-through ratio and median hold.")]
        [DataType(DataType.BinaryJson)]
        [Key(26)]
        public string Statistics { get; set; }

        [Column(Order = 28)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("Earliest archived transaction the node appeared on (UTC).")]
        [Key(27)]
        public DateTime FirstSeen { get; set; }

        [Column(Order = 29)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("Latest archived transaction the node appeared on (UTC).")]
        [Key(28)]
        public DateTime LastSeen { get; set; }

        [Column(Order = 30)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the cached features were last computed (UTC); null until the first nightly run.")]
        [Key(29)]
        public DateTime? ComputedDate { get; set; }
    }
}