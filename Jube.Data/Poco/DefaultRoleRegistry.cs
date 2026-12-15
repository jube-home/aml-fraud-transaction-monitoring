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
        "A template of a security role the platform ships: the product copy of a RoleRegistry that is copied into a tenant when its administrator provisions the default security roles. Global, so it holds no tenant, and written only when the database is migrated. Its permissions are in DefaultRoleRegistryPermission. A copy into a tenant carries the Guid of its template in RoleRegistry.DefaultTemplateGuid, and that marker is what says which default role it is, even after the role has been renamed. A role has no type of its own: the Key of its template is the type.")]
    [PrimaryKeyConstraint("PK_DefaultRoleRegistry")]
    [TableIndex("UX_DefaultRoleRegistry_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultRoleRegistry_Key", ["Key"], Unique = true)]
    public class DefaultRoleRegistry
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "A readable name that never changes, such as CaseAnalyst. The stem of the localisation resource keys Key.Name and Key.Description.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment(
            "The name the copy takes in a tenant, never localised: the process engine matches the candidate groups of a process task against the name of a role, so the name is an identifier. Matched without regard to case when a tenant already has a role of that name, which is then adopted instead of copied.")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The English description the copy takes when no localised description applies. Up to 500 characters.")]
        [Key(4)]
        public string Description { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the role holds every live permission specification at the moment of the copy, so a permission added later needs no change to the template, and the role has no rows in DefaultRoleRegistryPermission. 0 when the permissions are the rows of DefaultRoleRegistryPermission. Only the Administrator template is 1.")]
        [Key(5)]
        public short EveryPermission { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The order the templates are listed and copied in, ascending.")]
        [Key(6)]
        public int SortOrder { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(7)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(11)]
        public string DeletedUser { get; set; }
    }
}