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

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026111902000000)]
    public class AddProcessConfigurationSoftDelete : Migration
    {
        private static readonly string[] Tables =
        [
            "ProcessDefinition", "ProcessDefinitionVersion", "ProcessOffer", "ProcessBinding", "ProcessHook",
            "WorkingCalendar", "WorkingCalendarDay", "WorkingCalendarHoliday"
        ];

        private static readonly string[] RuntimeTables = ["ProcessTaskClaim", "ProcessTaskCompletion"];

        public override void Up()
        {
            foreach (var table in Tables)
            {
                AddSoftDeleteColumns(table);

                Alter.Table(table).AddColumn("ImportId").AsInt32().Nullable();

                Comment(table, "ImportId", "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            }

            foreach (var table in RuntimeTables)
            {
                AddSoftDeleteColumns(table);
            }

            ReplaceUniqueIndex("ProcessTaskClaim", "UX_ProcessTaskClaim_Task", "\"TenantRegistryId\", \"EngineTaskId\"");

            ReplaceUniqueIndex("ProcessTaskCompletion", "UX_ProcessTaskCompletion_Tenant_EngineTask",
                "\"TenantRegistryId\", \"EngineTaskId\"");

            ReplaceUniqueIndex("ProcessDefinition", "UX_ProcessDefinition_Tenant_Kind_Key",
                "\"TenantRegistryId\", \"KindId\", \"DefinitionKey\"");

            ReplaceUniqueIndex("ProcessDefinitionVersion", "UX_ProcessDefinitionVersion_Definition_Number",
                "\"ProcessDefinitionId\", \"VersionNumber\"");

            ReplaceUniqueIndex("ProcessOffer", "UX_ProcessOffer_Entity_DefinitionKey",
                "\"TenantRegistryId\", \"EntityKindId\", \"EntityGuid\", \"DefinitionKey\"");

            ReplaceUniqueIndex("ProcessBinding", "UX_ProcessBinding_Entity",
                "\"TenantRegistryId\", \"EntityKindId\", \"EntityGuid\", \"DecisionKindId\"");

            ReplaceUniqueIndex("WorkingCalendar", "UX_WorkingCalendar_Tenant", "\"TenantRegistryId\"");

            ReplaceUniqueIndex("WorkingCalendarHoliday", "UX_WorkingCalendarHoliday_Calendar_Date",
                "\"WorkingCalendarId\", \"HolidayDate\"");
        }

        public override void Down()
        {
        }

        private void AddSoftDeleteColumns(string table)
        {
            Alter.Table(table)
                .AddColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable();

            Comment(table, "Deleted", "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            Comment(table, "DeletedDate", "When the row was logically deleted, in UTC.");
            Comment(table, "DeletedUser", "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
        }

        private void ReplaceUniqueIndex(string table, string index, string columns)
        {
            Execute.Sql($"DROP INDEX IF EXISTS public.\"{index}\"");

            Execute.Sql($"CREATE UNIQUE INDEX \"{index}\" ON public.\"{table}\" ({columns}) WHERE \"Deleted\" = 0");
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
