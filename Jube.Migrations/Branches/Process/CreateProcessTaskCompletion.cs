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
    [Migration(2026111717000000)]
    public class CreateProcessTaskCompletion : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessTaskCompletion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("ProcessInstanceId").AsString(100).NotNullable()
                .WithColumn("FormEntryId").AsInt32().Nullable()
                .WithColumn("CompletedUser").AsString(255).NotNullable()
                .WithColumn("StartedDate").AsDateTime().NotNullable()
                .WithColumn("AcknowledgedDate").AsDateTime().Nullable();

            Create.Index("UX_ProcessTaskCompletion_Tenant_EngineTask").OnTable("ProcessTaskCompletion").WithOptions()
                .Unique()
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("EngineTaskId").Ascending();

            Comment("ProcessTaskCompletion",
                "One row for each process user task a person has completed through Jube, keyed by the engine's task "
                + "id. It is what makes completing a task safe to retry: the form entry is saved once and its id is "
                + "recorded here, so a retry after the engine call failed completes the task without saving the "
                + "entry again.");

            Comment("ProcessTaskCompletion", "FormEntryId",
                "The case form entry the person submitted for the task, once saved. Null for a task with no form "
                + "or before the entry was saved.");

            Comment("ProcessTaskCompletion", "AcknowledgedDate",
                "When the engine accepted the completion. Null means the engine has not yet been told, and the next "
                + "attempt reports it.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{quoted}'");
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"""
                         DO $$
                         BEGIN
                           IF EXISTS (SELECT 1 FROM information_schema.columns
                                      WHERE table_schema = 'public' AND table_name = '{table}'
                                        AND column_name = '{column}') THEN
                             EXECUTE format('COMMENT ON COLUMN public."{table}"."{column}" IS %L', '{quoted}');
                           END IF;
                         END $$;
                         """);
        }
    }
}
