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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class DefaultRoleTemplateSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateDefaultRoleRegistry(migration);
            CreateDefaultRoleRegistryPermission(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_DefaultRoleRegistryPermission_DefaultRoleRegistryId")
                .FromTable("DefaultRoleRegistryPermission").ForeignColumn("DefaultRoleRegistryId")
                .ToTable("DefaultRoleRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_DefaultRoleRegistryPermission_PermissionSpecificationId")
                .FromTable("DefaultRoleRegistryPermission").ForeignColumn("PermissionSpecificationId")
                .ToTable("PermissionSpecification").PrimaryColumn("Id");
        }

        private static void CreateDefaultRoleRegistry(Migration migration)
        {
            migration.Create.Table("DefaultRoleRegistry")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("Name").AsString(255).NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("EveryPermission").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("SortOrder").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultRoleRegistry_Guid").OnTable("DefaultRoleRegistry").OnColumn("Guid")
                .Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultRoleRegistry_Key").OnTable("DefaultRoleRegistry").OnColumn("Key")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "DefaultRoleRegistry",
                "A template of a security role the platform ships: the product copy of a RoleRegistry that is copied into a tenant when its administrator provisions the default security roles. Global, so it holds no tenant, and written only when the database is migrated. Its permissions are in DefaultRoleRegistryPermission. A copy into a tenant carries the Guid of its template in RoleRegistry.DefaultTemplateGuid, and that marker is what says which default role it is, even after the role has been renamed. A role has no type of its own: the Key of its template is the type.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "Guid",
                "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "Key",
                "A readable name that never changes, such as CaseAnalyst. The stem of the localisation resource keys Key.Name and Key.Description.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "Name",
                "The name the copy takes in a tenant, never localised: the process engine matches the candidate groups of a process task against the name of a role, so the name is an identifier. Matched without regard to case when a tenant already has a role of that name, which is then adopted instead of copied.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "Description",
                "The English description the copy takes when no localised description applies. Up to 500 characters.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "EveryPermission",
                "1 when the role holds every live permission specification at the moment of the copy, so a permission added later needs no change to the template, and the role has no rows in DefaultRoleRegistryPermission. 0 when the permissions are the rows of DefaultRoleRegistryPermission. Only the Administrator template is 1.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "SortOrder",
                "The order the templates are listed and copied in, ascending.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistry", "DeletedUser", "Who withdrew the template.");
        }

        private static void CreateDefaultRoleRegistryPermission(Migration migration)
        {
            migration.Create.Table("DefaultRoleRegistryPermission")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("DefaultRoleRegistryId").AsInt32().NotNullable()
                .WithColumn("PermissionSpecificationId").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultRoleRegistryPermission_Role_Permission")
                .OnTable("DefaultRoleRegistryPermission")
                .OnColumn("DefaultRoleRegistryId").Ascending().OnColumn("PermissionSpecificationId").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "DefaultRoleRegistryPermission",
                "One permission granted by a template role, copied into RoleRegistryPermission with the role. Global, written only when the database is migrated. The template that holds every permission has no rows here.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "DefaultRoleRegistryId",
                "The template role that grants the permission.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "PermissionSpecificationId",
                "The permission granted, the number of a PermissionSpecification. Never one of the deleted permissions 27, 41, 42 and 43, which have no effect.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "Deleted",
                "0 while the grant is shipped, 1 once it has been withdrawn.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "DeletedDate",
                "When the grant was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultRoleRegistryPermission", "DeletedUser",
                "Who withdrew the grant.");
        }
    }
}