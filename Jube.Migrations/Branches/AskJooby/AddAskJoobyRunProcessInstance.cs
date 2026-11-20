/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112007000000)]
    public class AddAskJoobyRunProcessInstance : Migration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("ProcessInstanceId").AsInt64().Nullable();

            Execute.Sql("COMMENT ON COLUMN public.\"AskJoobyRun\".\"ProcessInstanceId\" IS 'The process instance whose agent step started the turn, on the top level run only, so the runs monitor can link back to the process and the process can link to its run. Null when a person asked in the chat, and on turns from before it was recorded. It is the Id of the ProcessInstance row, with no foreign key because a process instance is erased independently of the conversation, which is retained.'");
        }

        public override void Down()
        {
        }
    }
}
