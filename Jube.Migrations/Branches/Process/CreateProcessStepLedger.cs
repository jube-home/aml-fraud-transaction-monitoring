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
    [Migration(2026111715000000)]
    public class CreateProcessStepLedger : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessStepLedger")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("ExternalTaskId").AsString(100).NotNullable()
                .WithColumn("Topic").AsString(200).NotNullable()
                .WithColumn("ProcessInstanceId").AsString(100).NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("ActivityId").AsString(255).Nullable()
                .WithColumn("BusinessKey").AsString(100).Nullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Attempts").AsInt32().NotNullable()
                .WithColumn("ResultJson").AsString(int.MaxValue).Nullable()
                .WithColumn("ErrorCode").AsString(64).Nullable()
                .WithColumn("Message").AsString(500).Nullable()
                .WithColumn("WorkerId").AsString(100).Nullable()
                .WithColumn("StartedDate").AsDateTime().NotNullable()
                .WithColumn("FinishedDate").AsDateTime().Nullable()
                .WithColumn("AcknowledgedDate").AsDateTime().Nullable();

            Create.Index("UX_ProcessStepLedger_Tenant_ExternalTask").OnTable("ProcessStepLedger").WithOptions()
                .Unique()
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("ExternalTaskId").Ascending();

            Create.Index().OnTable("ProcessStepLedger")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("ProcessInstanceId").Ascending();

            Comment("ProcessStepLedger",
                "One row for each process engine external task a Jube worker has picked up, written before the step "
                + "runs and finished before the engine is told. It is what makes a step run once: when the engine "
                + "redelivers a task whose lock expired, the stored outcome is replayed to the engine instead of "
                + "repeating the step's side effects.");

            Comment("ProcessStepLedger", "StatusId",
                "1 running, 2 completed, 3 ended with a modelled BPMN error, 4 failed and may be retried. A task "
                + "found still running when it is redelivered has an unknown outcome and is failed for a person to "
                + "decide.");

            Comment("ProcessStepLedger", "ResultJson",
                "JSON object of the variables the step returned to the process, before they were prefixed with "
                + "the activity id.");

            Comment("ProcessStepLedger", "ErrorCode",
                "The BPMN error code raised, or a short failure code; never error text from the engine or the "
                + "database.");

            Comment("ProcessStepLedger", "AcknowledgedDate",
                "When the engine accepted the outcome. Null with a finished outcome means the engine has not yet "
                + "been told, and the next delivery of the task reports it.");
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
