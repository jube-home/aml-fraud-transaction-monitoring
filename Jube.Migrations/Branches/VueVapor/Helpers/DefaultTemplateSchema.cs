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

    public static class DefaultTemplateSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateDefaultProvision(migration);
            CreateDefaultVisualisationRegistry(migration);
            CreateDefaultVisualisationRegistryParameter(migration);
            CreateDefaultVisualisationRegistryDatasource(migration);
            CreateDefaultVisualisationRegistryDatasourceSeries(migration);
            WithholdWriteOfTheTemplatesFromTheApplicationRole(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_DefaultProvision_TenantRegistryId_TenantRegistry_Id")
                .FromTable("DefaultProvision").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_DefaultVisualisationRegistryParameter_DefaultVisualisationRe")
                .FromTable("DefaultVisualisationRegistryParameter").ForeignColumn("DefaultVisualisationRegistryId")
                .ToTable("DefaultVisualisationRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_DefaultVisualisationRegistryDatasource_DefaultVisualisationR")
                .FromTable("DefaultVisualisationRegistryDatasource").ForeignColumn("DefaultVisualisationRegistryId")
                .ToTable("DefaultVisualisationRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_DefaultVisualisationRegistryDatasourceSeries_DefaultVisualis")
                .FromTable("DefaultVisualisationRegistryDatasourceSeries")
                .ForeignColumn("DefaultVisualisationRegistryDatasourceId")
                .ToTable("DefaultVisualisationRegistryDatasource").PrimaryColumn("Id");
        }

        private static void WithholdWriteOfTheTemplatesFromTheApplicationRole(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $revoke$
                                  BEGIN
                                      IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'jube_app') THEN
                                          REVOKE INSERT, UPDATE ON "DefaultVisualisationRegistry", "DefaultVisualisationRegistryParameter", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries", "DefaultProcessDefinition", "DefaultRoleRegistry", "DefaultRoleRegistryPermission", "DefaultWorkingCalendar", "DefaultWorkingCalendarDay" FROM jube_app;
                                      END IF;
                                  END
                                  $revoke$;
                                  """);
        }

        private static void CreateDefaultProvision(Migration migration)
        {
            migration.Create.Table("DefaultProvision")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("DefaultAreaId").AsInt16().NotNullable()
                .WithColumn("ProvisionedDate").AsDateTime().NotNullable()
                .WithColumn("ProvisionedUser").AsString(255).NotNullable()
                .WithColumn("ResetDate").AsDateTime().Nullable()
                .WithColumn("ResetUser").AsString(255).Nullable()
                .WithColumn("Generation").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultProvision_Guid").OnTable("DefaultProvision").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_DefaultProvision_Tenant_Area" ON "DefaultProvision" ("TenantRegistryId", "DefaultAreaId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "DefaultProvision",
                "The latch that proves a tenant has been given the default content of one area: one live row per tenant and area, written in the same transaction as the copy of the templates, so a tenant is provisioned at most once and the provisioning button becomes a reset afterwards. Also the record of who provisioned, when, and how many times the defaults have been reset. Tenant owned; the templates themselves are global and hold no tenant. Nothing is ever removed physically.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "Guid", "The public identity of the row.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "TenantRegistryId",
                "The tenant that was provisioned. Always the tenant of the session that pressed the button, never a value the client supplied.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "DefaultAreaId",
                "Enumeration (DefaultArea): 1 Visualisation, 2 Process, 3 Role, 4 WorkingCalendar. The family of default content the tenant was given.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "ProvisionedDate",
                "UTC. When the templates of the area were first copied into the tenant.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "ProvisionedUser",
                "The user who provisioned the area, or Administrator for the demonstration tenant.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "ResetDate",
                "UTC. When the defaults of the area were last reset. Null until the first reset.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "ResetUser",
                "The user who last reset the area. Null until the first reset.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "Generation",
                "How many times the defaults of the area have been reset: 0 when only provisioned. Part of the Guid of every copied row, so a reset never reuses the Guid of a row it replaced.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "Version",
                "The number of the latest change made to the row, counting the provision as 1.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "CreatedDate", "UTC. When the row was written.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "CreatedUser", "The user who wrote the row.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultProvision", "DeletedUser",
                "The user who logically deleted the row.");
        }

        private static void CreateDefaultVisualisationRegistry(Migration migration)
        {
            migration.Create.Table("DefaultVisualisationRegistry")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("ContextKindId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Columns").AsInt32().NotNullable()
                .WithColumn("ColumnWidth").AsInt32().NotNullable()
                .WithColumn("RowHeight").AsInt32().NotNullable()
                .WithColumn("SortOrder").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultVisualisationRegistry_Guid").OnTable("DefaultVisualisationRegistry")
                .OnColumn("Guid").Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultVisualisationRegistry_Key").OnTable("DefaultVisualisationRegistry")
                .OnColumn("Key").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "DefaultVisualisationRegistry",
                "A template of a dashboard the platform ships: the product copy of a VisualisationRegistry that is copied into a tenant when its administrator provisions the default dashboards. Global, so it holds no tenant, and written only when the database is migrated. Its parameters, datasources and series are in the three tables that follow. A copy into a tenant carries the Guid of its template in VisualisationRegistry.DefaultTemplateGuid.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Guid",
                "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Key",
                "A readable dotted path that never changes, such as Cases.Registers. The stem of the localisation resource keys Key.Name and Key.Description.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Name",
                "The English name the copy takes in a tenant when no localised name applies. Unique among the live dashboards of a tenant, so a copy whose name is already taken is suffixed (default).");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Description",
                "The English description the copy takes. Up to 500 characters.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "ContextKindId",
                "Where the copy is shown: 1 Directory, 2 Case. See VisualisationRegistry.ContextKindId.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Columns",
                "The number of columns of the dashboard grid of the copy.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "ColumnWidth",
                "The width of one grid column of the copy.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "RowHeight",
                "The height of one grid row of the copy.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "SortOrder",
                "The order the templates are listed and copied in, ascending.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistry", "DeletedUser",
                "Who withdrew the template.");
        }

        private static void CreateDefaultVisualisationRegistryParameter(Migration migration)
        {
            migration.Create.Table("DefaultVisualisationRegistryParameter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("DefaultVisualisationRegistryId").AsInt32().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("DataTypeId").AsInt16().NotNullable()
                .WithColumn("DefaultValue").AsString().Nullable()
                .WithColumn("Required").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultVisualisationRegistryParameter_Guid")
                .OnTable("DefaultVisualisationRegistryParameter").OnColumn("Guid").Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultVisualisationRegistryParameter_Key")
                .OnTable("DefaultVisualisationRegistryParameter").OnColumn("Key").Ascending().WithOptions().Unique();
            migration.Create.Index("IX_DefaultVisualisationRegistryParameter_RegistryId")
                .OnTable("DefaultVisualisationRegistryParameter").OnColumn("DefaultVisualisationRegistryId")
                .Ascending();

            SchemaComment.OnTable(migration, "DefaultVisualisationRegistryParameter",
                "A parameter a template dashboard prompts for, copied into VisualisationRegistryParameter with the dashboard. Global, written only when the database is migrated.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Guid",
                "The stable identity of the template, the same on every install.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "DefaultVisualisationRegistryId",
                "The template dashboard the parameter belongs to.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Key",
                "A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.From.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Name",
                "The parameter name, which is the token the SQL of the datasources binds, such as From. Never localised, because translating it would break the SQL.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Description",
                "The English description of what the parameter is for. Up to 500 characters.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "DataTypeId",
                "The data type of the parameter. See VisualisationRegistryParameter.DataTypeId.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "DefaultValue",
                "The value the parameter takes when the user supplies none. Null when it has none.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Required",
                "1 when the dashboard cannot run without a value, 0 when it can.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryParameter", "DeletedUser",
                "Who withdrew the template.");
        }

        private static void CreateDefaultVisualisationRegistryDatasource(Migration migration)
        {
            migration.Create.Table("DefaultVisualisationRegistryDatasource")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("DefaultVisualisationRegistryId").AsInt32().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("Command").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("IncludeGrid").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ColumnSpan").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("RowSpan").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("ColumnStart").AsInt32().Nullable()
                .WithColumn("RowStart").AsInt32().Nullable()
                .WithColumn("DisplayKindId").AsInt32().Nullable()
                .WithColumn("TemplateText").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultVisualisationRegistryDatasource_Guid")
                .OnTable("DefaultVisualisationRegistryDatasource").OnColumn("Guid").Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultVisualisationRegistryDatasource_Key")
                .OnTable("DefaultVisualisationRegistryDatasource").OnColumn("Key").Ascending().WithOptions().Unique();
            migration.Create.Index("IX_DefaultVisualisationRegistryDatasource_RegistryId")
                .OnTable("DefaultVisualisationRegistryDatasource").OnColumn("DefaultVisualisationRegistryId")
                .Ascending();

            SchemaComment.OnTable(migration, "DefaultVisualisationRegistryDatasource",
                "One tile of a template dashboard: the SQL it runs, how its result is drawn and where it sits in the grid, copied into VisualisationRegistryDatasource with the dashboard. Global, written only when the database is migrated.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Guid",
                "The stable identity of the template, the same on every install.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource",
                "DefaultVisualisationRegistryId", "The template dashboard the tile belongs to.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Key",
                "A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.OpenCasesByStatus.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Name",
                "The English name of the tile the copy takes when no localised name applies. Unique within its dashboard.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Description",
                "The English description of what the tile shows. Up to 500 characters.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Command",
                "The SQL the tile runs. It reads only fixed platform tables and the engine written sections of the archived transaction, never the payload fields or configuration of a model.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Priority",
                "The order of the tile on the dashboard when it has not been placed. See VisualisationRegistryDatasource.Priority.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "IncludeGrid",
                "1 when the result is also shown as a grid, 0 when only as the chart.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "ColumnSpan",
                "How many grid columns the tile spans.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "RowSpan",
                "How many grid rows the tile spans.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "ColumnStart",
                "The 1-based grid column the tile starts in, or null when it flows into the first free cell.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "RowStart",
                "The 1-based grid row the tile starts in, or null when it flows into the first free cell.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "DisplayKindId",
                "Which chart the tile is drawn as. See VisualisationRegistryDatasource.DisplayKindId.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "TemplateText",
                "The template the tile is drawn from when DisplayKindId is 29. Text inside it is English and is not localised.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasource", "DeletedUser",
                "Who withdrew the template.");
        }

        private static void CreateDefaultVisualisationRegistryDatasourceSeries(Migration migration)
        {
            migration.Create.Table("DefaultVisualisationRegistryDatasourceSeries")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("DefaultVisualisationRegistryDatasourceId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("DataTypeId").AsInt32().NotNullable()
                .WithColumn("Ordinal").AsInt32().NotNullable()
                .WithColumn("RoleId").AsInt32().Nullable()
                .WithColumn("RoleOrder").AsInt32().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("GridHidden").AsInt16().Nullable();

            migration.Create.Index("IX_DefaultVisualisationRegistryDatasourceSeries_DatasourceId")
                .OnTable("DefaultVisualisationRegistryDatasourceSeries")
                .OnColumn("DefaultVisualisationRegistryDatasourceId").Ascending();

            SchemaComment.OnTable(migration, "DefaultVisualisationRegistryDatasourceSeries",
                "A named, typed column a template tile is expected to return and the chart role it takes, copied into VisualisationRegistryDatasourceSeries. Global, written only when the database is migrated. Has no Guid because the table it is copied into has none.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries",
                "DefaultVisualisationRegistryDatasourceId", "The template tile the column belongs to.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "Name",
                "The column name, which is the alias in the SELECT list of the tile. Never localised.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "DataTypeId",
                "The data type of the column. See VisualisationRegistryDatasourceSeries.DataTypeId.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "Ordinal",
                "Position of the column in the SELECT list, counting from 1.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "RoleId",
                "The chart role the column is explicitly assigned to, or null. See VisualisationRegistryDatasourceSeries.RoleId.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "RoleOrder",
                "Order among the columns of the same role, or null when RoleId is null.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "GridHidden",
                "1 when the column is left out of the grid of the template tile, NULL or 0 when it is shown. Copied into VisualisationRegistryDatasourceSeries.GridHidden; see that column.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultVisualisationRegistryDatasourceSeries", "DeletedUser",
                "Who withdrew the template.");
        }
    }
}