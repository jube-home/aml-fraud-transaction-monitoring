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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A role within a tenant. Users are assigned a role by UserRegistry.RoleRegistryGuid, the role is granted permissions through RoleRegistryPermission, and it is given sight of individual case workflow objects through the tables whose names end in Role.")]
    [PrimaryKeyConstraint("PK_RoleRegistry")]
    [ForeignKeyConstraint("FK_RoleRegistry_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_RoleRegistry_Guid", ["Guid"])]
    [TableIndex("IX_RoleRegistry_ImportId", ["ImportId"])]
    public class RoleRegistry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 14)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string UpdatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(10)]
        public byte? Locked { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Version { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "RoleRegistryGuid", CanBeNull = false)]
        [Key(14)]
        public UserRegistry UserRegistry { get; set; }

        [Key(15)] public IEnumerable<RoleRegistryPermission> RoleRegistryPermission { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? ImportId { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Role Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(17)]
        public string Description { get; set; }

        [Column(Order = 17)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the DefaultRoleRegistry template this role was copied from, or adopted as, when the default security roles were provisioned or reset. Non-null means the role is a default role of the platform and says which one, even after the role has been renamed; NULL means a person created it. Never changed by editing the role and never shown in the form.")]
        [Key(18)]
        public Guid? DefaultTemplateGuid { get; set; }
    }
}