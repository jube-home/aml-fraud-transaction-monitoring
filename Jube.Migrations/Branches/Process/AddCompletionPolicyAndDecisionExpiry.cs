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
    [Migration(2026111726000000)]
    public class AddCompletionPolicyAndDecisionExpiry : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessHook").AddColumn("CompletionPolicyId").AsInt16().NotNullable().WithDefaultValue(0);
            Alter.Table("ProcessBinding").AddColumn("CompletionPolicyId").AsInt16().NotNullable().WithDefaultValue(0);
            Alter.Table("ProcessBinding").AddColumn("ExpireAfterHours").AsInt32().Nullable();
            Alter.Table("ProcessInstance").AddColumn("StateId").AsInt16().NotNullable().WithDefaultValue(1);
            Alter.Table("ProcessInstance").AddColumn("EndedDate").AsDateTime().Nullable();
            Alter.Table("ProcessInstance").AddColumn("EndedUser").AsString(200).Nullable();
            Alter.Table("ProcessInstance").AddColumn("EndedNote").AsString(2000).Nullable();
            Alter.Table("CaseDecisionRequest").AddColumn("ExpiresDate").AsDateTime().Nullable();

            Create.Index("IX_ProcessInstance_Running").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("BusinessKey").Ascending()
                .OnColumn("StateId").Ascending();

            Execute.Sql("CREATE INDEX \"IX_CaseDecisionRequest_Expiry\" ON public.\"CaseDecisionRequest\" "
                        + "(\"ExpiresDate\") WHERE \"StateId\" = 1 AND \"ExpiresDate\" IS NOT NULL");

            Comment("ProcessHook", "CompletionPolicyId", "What the case may not do while an instance this hook started for it is still running: 0 nothing, 1 it may not be closed, 2 it may not leave the status the hook's binding is on.");
            Comment("ProcessBinding", "CompletionPolicyId", "For a binding that starts a process (decision 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running. Copied to the managed hook.");
            Comment("ProcessBinding", "ExpireAfterHours", "For a binding that decides an action: the hours after which a request still waiting is expired. Null means it never expires by itself.");
            Comment("ProcessInstance", "StateId", "1 running, 2 completed, 3 terminated by the engine, 4 cancelled by a person. Refreshed from the engine when a completion policy is checked.");
            Comment("ProcessInstance", "EndedDate", "When the instance was seen to have ended.");
            Comment("ProcessInstance", "EndedUser", "Who cancelled the instance, when a person did.");
            Comment("ProcessInstance", "EndedNote", "The reason given when a person cancelled the instance.");
            Comment("CaseDecisionRequest", "ExpiresDate", "When a request still pending is expired by the sweeper. Null means it does not expire by itself.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
