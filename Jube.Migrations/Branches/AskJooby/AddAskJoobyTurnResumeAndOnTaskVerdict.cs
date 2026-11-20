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
    [Migration(2026112004000000)]
    public class AddAskJoobyTurnResumeAndOnTaskVerdict : Migration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("ResumePlanJson").AsString(int.MaxValue).Nullable()
                .AddColumn("ResumeDigest").AsString(int.MaxValue).Nullable()
                .AddColumn("ResumeFromRunId").AsInt32().Nullable();

            Execute.Sql("CREATE INDEX \"IX_AskJoobyRun_ResumeFromRunId\" ON public.\"AskJoobyRun\" "
                        + "(\"ResumeFromRunId\") WHERE \"ResumeFromRunId\" IS NOT NULL");

            Comment("AskJoobyRun", "ResumePlanJson",
                "The plan as it stood when a turn ended for any reason other than completing, as JSON: the revision, the reason it was last changed and each step with its number, wording, specialist, stable, check and status (pending, in_progress, done, blocked, skipped or returned). It is what lets the Continue action hand the unfinished plan, with its marks, to the next turn. Only the top level run carries it, and only when the turn ended early and had a plan; null otherwise.");

            Comment("AskJoobyRun", "ResumeDigest",
                "A short digest of the evidence a turn had gathered when it ended for any reason other than completing: the tool calls that were made and the head of what each returned or why it failed, and the first lines of what each specialist reported. It is built from the record of the turn by code and not written by the model, and it is capped in length. The next turn started by the Continue action receives it so that work already done is not repeated. Only the top level run carries it; null when the turn completed or gathered nothing.");

            Comment("AskJoobyRun", "ResumeFromRunId",
                "On the top level run of a turn that was started by the Continue action, the Id of the earlier top level run whose plan and evidence digest it picked up. A run that is named here has been continued, so it is not offered for continuing again. Null on every other run.");

            Comment("AskJoobyRun", "HealthFlags",
                "A bitmask of the health badges the turn earned, written when the turn ends and again when something later changes it: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk (the validation pass judged that the answer only partly addressed the request, or did not address it), 8192 NotWhatIAsked (the person who asked flagged the answer as not what they asked). Only the top level run carries it. Null while the turn is live and for turns from before it was recorded, where the monitor works the badges out from the turn's rows instead.");

            Comment("AskJoobyTurnEvent", "KindId",
                "What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer (the turn was told once it was close to a limit), 5 DriftDetected (the drift detector saw a signal that the turn had moved away from the request), 6 DriftSteer (the turn was reminded of the request and the step it was on), 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume (this turn was started by the Continue action and picked up the plan and evidence digest of an earlier turn that ended early), 13 UserFlag (the person who asked flagged the answer as not what they asked), 14 CompactionFailed, 15 Compacted, 16 OnTaskVerdict (the validation pass judged whether the answer addressed the request: yes, partial or no, with the plan steps it found unaddressed when a plan existed). Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear. 14 and 15 are raised after the turn has ended, when the conversation grew long enough to be summarised: 15 says it was summarised and how many messages were kept word for word, 14 says the attempt failed or timed out and the conversation was left as it was. 5 and 6 carry the signals that fired: OffPlanSpawns, PlanStalled, NoNewEvidence and NoPlan. 13 is raised after the turn has ended, when the person flags the answer.");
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
