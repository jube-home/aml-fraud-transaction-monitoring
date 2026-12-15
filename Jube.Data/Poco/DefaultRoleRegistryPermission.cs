/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "One permission granted by a template role, copied into RoleRegistryPermission with the role. Global, written only when the database is migrated. The template that holds every permission has no rows here.")]
    [PrimaryKeyConstraint("PK_DefaultRoleRegistryPermission")]
    [ForeignKeyConstraint("FK_DefaultRoleRegistryPermission_DefaultRoleRegistryId", ["DefaultRoleRegistryId"],
        "DefaultRoleRegistry", ["Id"])]
    [ForeignKeyConstraint("FK_DefaultRoleRegistryPermission_PermissionSpecificationId", ["PermissionSpecificationId"],
        "PermissionSpecification", ["Id"])]
    [TableIndex("UX_DefaultRoleRegistryPermission_Role_Permission",
        ["DefaultRoleRegistryId", "PermissionSpecificationId"], Unique = true)]
    public class DefaultRoleRegistryPermission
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
        [ColumnComment("The template role that grants the permission.")]
        [Key(1)]
        public int DefaultRoleRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The permission granted, the number of a PermissionSpecification. Never one of the deleted permissions 27, 41, 42 and 43, which have no effect.")]
        [Key(2)]
        public int PermissionSpecificationId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(3)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 while the grant is shipped, 1 once it has been withdrawn.")]
        [Key(5)]
        public byte Deleted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the grant was withdrawn, in UTC.")]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the grant.")]
        [Key(7)]
        public string DeletedUser { get; set; }
    }
}