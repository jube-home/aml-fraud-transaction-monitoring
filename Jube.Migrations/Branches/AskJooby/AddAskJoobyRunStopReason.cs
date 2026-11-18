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

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026111711000000)]
    public class AddAskJoobyRunStopReason : Migration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("StopReasonId").AsInt16().Nullable();

            Execute.Sql("""
                        COMMENT ON COLUMN public."AskJoobyRun"."StopReasonId" IS
                        'Why a top level turn ended, as a code: 1 completed normally, 2 steered to answer, 3 model call limit, 4 time limit, 5 silence from the run, 6 token budget, 7 limit on specialists sent out, 8 tool call limit, 9 delegation depth, 10 the same step repeated, 11 work handed back too often, 12 blocked by a guard, 13 an error part way through, 14 cancelled by the user. Only the top level run of a turn carries one; specialist runs and runs from before this was recorded are null. Where it is any of 3 to 11 or 13 the reply was written from the evidence gathered so far, not from a finished investigation.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
