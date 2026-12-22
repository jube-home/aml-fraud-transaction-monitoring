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
        "Per node and tag name, the graph distance in hops to the nearest transaction or case carrying that tag, with the counts of tagged nodes within one, two and three hops. Rewritten per tenant by every distance cycle; a node absent for a tag is beyond the distance cap.")]
    [PrimaryKeyConstraint("GraphNodeTag_pkey")]
    [TableIndex("IX_GraphNodeTag_Node_Tag", ["GraphNodeId", "Tag"], Unique = true)]
    [TableIndex("IX_GraphNodeTag_Tenant_Tag", ["TenantRegistryId", "Tag", "Distance"], Predicate = "\"Deleted\" = 0")]
    public class GraphNodeTag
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
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The node the distances are measured from, matching GraphNode.Id.")]
        [Key(2)]
        public long GraphNodeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The tag name.")]
        [Key(3)]
        public string Tag { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Hops from the node to the nearest node carrying the tag; 0 when the node itself carries it.")]
        [Key(4)]
        public short Distance { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of nodes carrying the tag within one hop.")]
        [Key(5)]
        public int Within1 { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of nodes carrying the tag within two hops.")]
        [Key(6)]
        public int Within2 { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of nodes carrying the tag within three hops.")]
        [Key(7)]
        public int Within3 { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the distance cycle that wrote the row ran (UTC).")]
        [Key(8)]
        public DateTime ComputedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(11)]
        public string DeletedUser { get; set; }
    }
}