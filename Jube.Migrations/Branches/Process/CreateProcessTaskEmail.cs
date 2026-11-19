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
    [Migration(2026111795000001)]
    public class CreateProcessTaskEmail : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessTaskEmail")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("RecipientUser").AsString(255).NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            Create.Index("UX_ProcessTaskEmail_Tenant_Task_Recipient_Kind").OnTable("ProcessTaskEmail")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EngineTaskId").Ascending()
                .OnColumn("RecipientUser").Ascending().OnColumn("KindId").Ascending().WithOptions().Unique();

            Execute.Sql("COMMENT ON TABLE public.\"ProcessTaskEmail\" IS "
                        + "'One row for each email the process task notifier has sent, or tried to send, to one person "
                        + "about one process user task. A row is written before the email is sent, so a restart can "
                        + "never send the same email twice: a task is told about at most once per person per kind. "
                        + "Used only when the ProcessTaskEmail setting is True. Holds no email text and no address.'");

            Comment("ProcessTaskEmail", "TenantRegistryId", "The tenant of the task.");
            Comment("ProcessTaskEmail", "EngineTaskId", "The process engine's identifier of the user task the email was about.");
            Comment("ProcessTaskEmail", "RecipientUser", "The Jube user name the email was sent to.");
            Comment("ProcessTaskEmail", "KindId", "Why the email was sent: 1 the task was created for the person or their role, 2 the task became overdue.");
            Comment("ProcessTaskEmail", "StatusId", "What happened: 1 sent, 2 the mail server refused or failed and the email is not retried.");
            Comment("ProcessTaskEmail", "CreatedDate", "When the notifier claimed the email, in UTC.");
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
