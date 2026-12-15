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
        "A community found by the nightly community detection over the hub-pruned tenant graph, with its size, density and the confirmed-case rate of its members. GraphNode.CommunityId points here. Rows not produced by the latest run are marked deleted.")]
    [PrimaryKeyConstraint("GraphCommunity_pkey")]
    [TableIndex("IX_GraphCommunity_Tenant", ["TenantRegistryId", "Deleted"])]
    public class GraphCommunity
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Nodes in the community.")]
        [Key(2)]
        public int Size { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("Edges inside the community divided by the possible edges.")]
        [Key(3)]
        public double Density { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Members whose case key closed as Confirmed.")]
        [Key(4)]
        public int ConfirmedCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Members whose case key closed with any outcome.")]
        [Key(5)]
        public int ClosedCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("ConfirmedCount over members, null when no member has a closed case.")]
        [Key(6)]
        public double? ConfirmedRate { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("ConfirmedRate over the tenant-wide confirmed rate; above 1 means riskier than typical.")]
        [Key(7)]
        public double? TenantRateRatio { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The dominant node types of the community, for the panel.")]
        [Key(8)]
        public string Label { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the community detection that produced the community ran (UTC).")]
        [Key(9)]
        public DateTime ComputedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(10)]
        public byte Deleted { get; set; }
    }
}