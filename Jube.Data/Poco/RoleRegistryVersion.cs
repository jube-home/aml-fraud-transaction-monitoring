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
        "Audit history for RoleRegistry. On update the superseded RoleRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. RoleRegistryId points back at the live row. See RoleRegistry for what the columns mean.")]
    [PrimaryKeyConstraint("PK_RoleRegistryVersion")]
    [ForeignKeyConstraint("FK_RoleRegistryVersion_RoleRegistryId_RoleRegistry_Id", ["RoleRegistryId"], "RoleRegistry",
        ["Id"])]
    public class RoleRegistryVersion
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
        [Key(1)]
        public int RoleRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string UpdatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(10)]
        public byte? Locked { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.")]
        [Key(14)]
        public string Description { get; set; }

        [Column(Order = 17)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The DefaultTemplateGuid the Role Registry carried at the moment this superseded version was copied out of the live row in RoleRegistry.")]
        [Key(15)]
        public Guid? DefaultTemplateGuid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [IgnoreMember]
        public Guid? Guid { get; set; }
    }
}