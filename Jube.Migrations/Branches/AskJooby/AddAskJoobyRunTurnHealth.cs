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
    [Migration(2026112006000000)]
    public class AddAskJoobyRunTurnHealth : Migration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("HealthLevelId").AsByte().Nullable()
                .AddColumn("HealthEffortId").AsByte().Nullable()
                .AddColumn("PeakHealthLevelId").AsByte().Nullable()
                .AddColumn("PeakHealthEffortId").AsByte().Nullable();

            Comment("AskJoobyRun", "HealthLevelId",
                "How well the turn was going the last time it was graded, on the top level run only: 1 OnTrack, 2 Watching (a limit is more than half used, a drift signal fired, a health badge was earned or the effort was heavy) or 3 OffTrack (a limit is nearly used up, two drift signals fired together, or the turn was ended for moving away from the request). It is graded by code from the facts of the turn, with no model call, each time the turn changes and once more when it ends, so on a finished turn it is the grade at the end. It only informs and never stops or steers a turn. Null on turns from before it was recorded, where the monitor works the grade out from the turn's rows instead.");

            Comment("AskJoobyRun", "HealthEffortId",
                "How proportionate the effort the turn used was the last time it was graded, on the top level run only: 1 Proportionate, 2 Heavy or 3 Extreme. It is judged from documentation searches, tool calls and specialists sent out, calls that repeated an earlier one or brought nothing new, calls made after there was enough evidence to answer, specialists beyond what the plan has steps for, and tokens spent for each piece of evidence, against the thresholds in the Staying on trail settings. A turn can reach the right answer and still be Extreme. Null on turns from before it was recorded.");

            Comment("AskJoobyRun", "PeakHealthLevelId",
                "The worst grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthLevelId. A turn that was Off track and then recovered shows Off track here and On track or Watching in HealthLevelId. Null on turns from before it was recorded.");

            Comment("AskJoobyRun", "PeakHealthEffortId",
                "The heaviest effort grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthEffortId. Null on turns from before it was recorded.");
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
