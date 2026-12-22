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
        "A saved exploration on the Graph page, per user: the seed, window, layout, edge filter and expanded nodes as an address string, like CaseSearchFilter. Never versioned and never approved.")]
    [PrimaryKeyConstraint("GraphExploration_pkey")]
    [TableIndex("IX_GraphExploration_Tenant_User", ["TenantRegistryId", "User", "Deleted"])]
    public class GraphExploration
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
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who saved it; explorations are private.")]
        [Key(2)]
        public string User { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Guid of the Graph Registry the exploration is on.")]
        [Key(4)]
        public Guid GraphRegistryGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The Graph page address (query string) that restores the view.")]
        [Key(5)]
        public string Address { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment("Optional pinned node positions as JSON, passed to the layout as anchors.")]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string Pinned { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(7)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }
    }
}