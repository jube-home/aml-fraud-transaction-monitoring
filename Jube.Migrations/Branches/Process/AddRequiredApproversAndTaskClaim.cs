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
    [Migration(2026111728000000)]
    public class AddRequiredApproversAndTaskClaim : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessBinding").AddColumn("RequiredApprovers").AsInt32().NotNullable().WithDefaultValue(1);
            Alter.Table("ProcessBinding").AddColumn("AllowOutside").AsBoolean().NotNullable().WithDefaultValue(true);

            Create.Table("ProcessTaskClaim")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("ClaimedUser").AsString(200).NotNullable()
                .WithColumn("ClaimedDate").AsDateTime().NotNullable();

            Create.Index("UX_ProcessTaskClaim_Task").OnTable("ProcessTaskClaim")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EngineTaskId").Ascending().WithOptions().Unique();

            Comment("ProcessBinding", "RequiredApprovers", "For a binding that decides an action: the number of different people, other than the requester, who must have completed a task of the process before its apply step will act. At least 1. The diagram can ask for more through the requiredApprovers variable and never fewer.");
            Comment("ProcessBinding", "AllowOutside", "For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. True leaves them usable.");

            Execute.Sql("COMMENT ON TABLE public.\"ProcessTaskClaim\" IS "
                        + "'Who claimed a process task and when, so a task held too long can be released and a "
                        + "supervisor can see how long it has been held. A row exists only while the task is claimed.'");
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
