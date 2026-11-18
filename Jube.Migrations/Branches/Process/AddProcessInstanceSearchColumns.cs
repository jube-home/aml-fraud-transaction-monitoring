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
    [Migration(2026111732000000)]
    public class AddProcessInstanceSearchColumns : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessInstance")
                .AddColumn("CurrentStepKey").AsString(100).Nullable()
                .AddColumn("CurrentStepName").AsString(200).Nullable()
                .AddColumn("WaitingOnKindId").AsInt16().Nullable()
                .AddColumn("WaitingOnName").AsString(200).Nullable()
                .AddColumn("WaitingSince").AsDateTime().Nullable()
                .AddColumn("DueDate").AsDateTime().Nullable()
                .AddColumn("Overdue").AsBoolean().NotNullable().WithDefaultValue(false)
                .AddColumn("HasIncident").AsBoolean().NotNullable().WithDefaultValue(false)
                .AddColumn("LastChangeDate").AsDateTime().Nullable()
                .AddColumn("Outcome").AsString(200).Nullable()
                .AddColumn("MirroredDate").AsDateTime().Nullable();

            Create.Index("IX_ProcessInstance_Tenant_State_DefinitionKey").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("StateId").Ascending()
                .OnColumn("DefinitionKey").Ascending();

            Execute.Sql("COMMENT ON TABLE public.\"ProcessInstance\" IS "
                        + "'One process Jube started on the process engine, for a business key such as a case id. "
                        + "StateId is 1 running, 2 completed, 3 terminated, 4 cancelled. The columns from "
                        + "CurrentStepKey to MirroredDate are a searchable copy of what the engine knows, refreshed "
                        + "about every 30 seconds while the instance runs, so it can be filtered and sorted without "
                        + "asking the engine; they can lag the engine by that long.'");

            Comment("CurrentStepKey", "The BPMN element id of the step the instance is at now, from the open task or the engine's open activity. Null before the first refresh.");
            Comment("CurrentStepName", "The name of the step the instance is at now, as shown to people. Falls back to the element id when the diagram gives no name.");
            Comment("WaitingOnKindId", "What the instance waits for: 1 a role (an unclaimed task for a candidate group), 2 a person (a claimed task), 3 a timer, 4 a message or reply, 5 nothing (the engine or a Jube step is working). Null before the first refresh.");
            Comment("WaitingOnName", "The role name for a role wait, the user name for a person wait, otherwise null.");
            Comment("WaitingSince", "When the current wait began: the task created time, or the start of the open activity.");
            Comment("DueDate", "When the open task falls due, from the due period on the task in the diagram. Null when the step has no due period.");
            Comment("Overdue", "True when the open task is past its DueDate at the last refresh.");
            Comment("HasIncident", "True when a step of the instance failed and has not been put right, taken from the step ledger at the last refresh.");
            Comment("LastChangeDate", "When the instance last moved to a different step or a different wait. Falls back to CreatedDate when never changed.");
            Comment("Outcome", "The value of the process variable named outcome when the instance ended, otherwise null.");
            Comment("MirroredDate", "When the searchable columns were last refreshed from the engine. Show it as the as of time of any list built on them.");
        }

        public override void Down()
        {
        }

        private void Comment(string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"ProcessInstance\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
