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
        "One comparison of a tenant's configuration, kept as an audit of what was compared and what differed: two snapshots, a snapshot against the live tenant, or the live tenant against a .jemp package about to be imported. Json holds the full result as plain json so it reads exactly as it was produced. Replaces the former ExportPeek table: rows written before DiffKindId existed have a NULL DiffKindId and are peeks, a readable rendering of what an export would contain, with no left or right side.")]
    [PrimaryKeyConstraint("PK_ExportPeek")]
    [ForeignKeyConstraint("FK_ExportPeek_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_ExportPeek_Guid", ["Guid"])]
    [TableIndex("IX_PreservationDiff_TenantRegistryId_CreatedDate", ["TenantRegistryId", "CreatedDate DESC"])]
    public class PreservationDiff
    {
        [Column("Id", Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 9)]
        [ColumnType("json")]
        [Nullable]
        [DataType(DataType.Json)]
        [Key(3)]
        public string Json { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What was compared, an enumeration id: 1=Two snapshots, 2=A snapshot against the live tenant, 3=The live tenant against a .jemp package an import was previewed for, 4=The live tenant against a snapshot a restore was previewed for. NULL means a legacy peek that predates the diff.")]
        [Key(4)]
        public byte? DiffKindId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The snapshot on the left (the earlier state) of the comparison. NULL when the left side is the live tenant or the row is a legacy peek.")]
        [Key(10)]
        public int? LeftSnapshotId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The snapshot on the right (the later state, or the state being moved to) of the comparison. NULL when the right side is the live tenant or a .jemp package, or the row is a legacy peek.")]
        [Key(11)]
        public int? RightSnapshotId { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A human label for a right side that is not a snapshot, such as the guid of the .jemp package a preview was made for. NULL otherwise.")]
        [Key(12)]
        public string RightLabel { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many entities exist on the right but not the left, counting every nested entity of an added entity. NULL for a legacy peek.")]
        [Key(13)]
        public int? AddedCount { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many entities exist on the left but not the right, counting every nested entity of a removed entity. NULL for a legacy peek.")]
        [Key(14)]
        public int? RemovedCount { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many entities exist on both sides with at least one property differing, ignoring identifiers, audit stamps and references to other entities. NULL for a legacy peek.")]
        [Key(15)]
        public int? ChangedCount { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(5)]
        public byte? InError { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string ErrorStack { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CompletedDate { get; set; }
    }
}