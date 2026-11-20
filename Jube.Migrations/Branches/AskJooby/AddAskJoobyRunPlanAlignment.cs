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
    [Migration(2026112001000000)]
    public class AddAskJoobyRunPlanAlignment : Migration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("PlanAlignmentId").AsByte().Nullable()
                .AddColumn("PlanStepNumber").AsInt32().Nullable();

            Comment("PlanAlignmentId",
                "How the specialist this run is served the plan of the turn that sent it out, decided in code at the moment it was started. 0 None, the turn had no plan when it was started or the run was sent out by a specialist rather than by the top level agent. 1 OnPlan, the specialist or its stable matched an open step of the plan. 2 OffPlan, it matched no open step and was sent anyway, after the first attempt was refused once with a request to add a step or answer directly. 3 Repeat, a second specialist of the same kind was asked the same task; a repeat is refused rather than started, so it is counted in the turn events and does not normally appear on a run. Null on runs from before the alignment was recorded, and on the top level run, where the monitor works it out from the plan and the delegations instead.");

            Comment("PlanStepNumber",
                "The number, starting at 1, of the plan step this run was sent out to serve, taken from the plan revision in force when it was started. Null when PlanAlignmentId is not 1 and on the top level run. The plan step moves to in progress when the run starts and to returned, which is done pending the caller's check, when its report comes back.");
        }

        public override void Down()
        {
        }

        private void Comment(string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"AskJoobyRun\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
