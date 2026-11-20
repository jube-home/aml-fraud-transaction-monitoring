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
    [Migration(2026112003000000)]
    public class UpdateAskJoobyDriftStopReasonAndTurnEventComments : Migration
    {
        public override void Up()
        {
            Comment("AskJoobyRun", "StopReasonId",
                "Why the turn ended, on the top level run only. 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped (someone pressed Stop and the turn answered from the evidence it had), 16 Drift (the turn moved away from the request, was reminded of it, did not get back on track within the window and was ended in enforce mode, answering from the evidence it had), 17 Abandoned (the node running the turn stopped heartbeating and the turn was closed by the sweep). Null on delegated runs and on turns recorded before reasons existed.");

            Comment("AskJoobyTurnEvent", "KindId",
                "What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer (the turn was told once it was close to a limit), 5 DriftDetected (the drift detector saw a signal that the turn had moved away from the request), 6 DriftSteer (the turn was reminded of the request and the step it was on), 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume, 13 UserFlag, 14 CompactionFailed, 15 Compacted. Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear. 14 and 15 are raised after the turn has ended, when the conversation grew long enough to be summarised: 15 says it was summarised and how many messages were kept word for word, 14 says the attempt failed or timed out and the conversation was left as it was. 5 and 6 carry the signals that fired: OffPlanSpawns, PlanStalled, NoNewEvidence and NoPlan.");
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
