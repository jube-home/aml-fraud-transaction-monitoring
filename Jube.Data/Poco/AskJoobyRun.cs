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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One agent run, which is either the top level turn or a specialist spawned by one, linked to its parent by ParentAskJoobyRunId. AgentType says which specialist it was and Depth how far down the spawn tree it sat.")]
    [PrimaryKeyConstraint("PK_AskJoobyRun")]
    [ForeignKeyConstraint("FK_AskJoobyRun_AskJoobyConversationId_AskJoobyConversation_Id", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyRun_ParentAskJoobyRunId_AskJoobyRun_Id", ["ParentAskJoobyRunId"], "AskJoobyRun",
        ["Id"])]
    [TableIndex("IX_AskJoobyRun_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyRun_AskJoobyRoutingId", ["AskJoobyRoutingId"])]
    [TableIndex("IX_AskJoobyRun_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_AskJoobyRun_ParentAskJoobyRunId", ["ParentAskJoobyRunId"])]
    [TableIndex("IX_AskJoobyRun_ResumeFromRunId", ["ResumeFromRunId"], Predicate = "\"ResumeFromRunId\" IS NOT NULL")]
    [TableIndex("IX_AskJoobyRun_Root_LastActivityDate", ["LastActivityDate"],
        Predicate = "\"ParentAskJoobyRunId\" IS NULL AND \"StatusId\" = 1")]
    [TableIndex("IX_AskJoobyRun_TenantRegistryId", ["TenantRegistryId"])]
    public class AskJoobyRun
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? ParentAskJoobyRunId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string AgentType { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? Depth { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string Task { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string Result { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public byte? StatusId { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? DurationMs { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The routing decision that produced this run. Set only on the top level run of a turn: a delegated child reaches its route through ParentAskJoobyRunId, and stamping it on every child would say each had been routed, which no child was.")]
        [Key(12)]
        public int? AskJoobyRoutingId { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Why the turn ended, on the top level run only. 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped (someone pressed Stop and the turn answered from the evidence it had), 16 Drift (the turn moved away from the request, was reminded of it, did not get back on track within the window and was ended in enforce mode, answering from the evidence it had), 17 Abandoned (the node running the turn stopped heartbeating and the turn was closed by the sweep). Null on delegated runs and on turns recorded before reasons existed.")]
        [Key(13)]
        public byte? StopReasonId { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [ColumnComment(
            "A short fingerprint of the effective Ask Jooby settings, and the highest override version among them, that the turn started with. Only the top level run of a turn carries one. Two turns with the same stamp ran under identical settings, so a change in how turns behave can be compared before and after a setting was edited. Null for turns from before this was recorded.")]
        [Key(14)]
        public string SettingsStamp { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "The heartbeat of a live turn, in UTC from the database clock. The node running the turn writes it about every 10 seconds on the top level run for as long as the turn is alive, so a turn whose heartbeat is more than 30 seconds old belongs to a node that has died and is shown as abandoned. Null on a delegated child run and on turns from before the heartbeat existed, where the creation date stands in for it.")]
        [Key(15)]
        public DateTime? LastActivityDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When someone asked for this turn to be stopped, in UTC. Set once, by the first request, on the top level run. The stop itself is carried by a row in AskJoobyTurnCommand that the node running the turn consumes, so this column records that a stop was requested, not that it has taken effect; StopReasonId records how the turn actually ended.")]
        [Key(16)]
        public DateTime? StopRequestedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who first asked for this turn to be stopped: the person who started it, or an administrator holding the control permission.")]
        [Key(17)]
        public string StopRequestedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "A bitmask of the health badges the turn earned, written when the turn ends and again when something later changes it: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk (the validation pass judged that the answer only partly addressed the request, or did not address it), 8192 NotWhatIAsked (the person who asked flagged the answer as not what they asked). Only the top level run carries it. Null while the turn is live and for turns from before it was recorded, where the monitor works the badges out from the turn's rows instead.")]
        [Key(18)]
        public int? HealthFlags { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How the specialist this run is served the plan of the turn that sent it out, decided in code at the moment it was started. 0 None, the turn had no plan when it was started or the run was sent out by a specialist rather than by the top level agent. 1 OnPlan, the specialist or its stable matched an open step of the plan. 2 OffPlan, it matched no open step and was sent anyway, after the first attempt was refused once with a request to add a step or answer directly. 3 Repeat, a second specialist of the same kind was asked the same task; a repeat is refused rather than started, so it is counted in the turn events and does not normally appear on a run. Null on runs from before the alignment was recorded, and on the top level run, where the monitor works it out from the plan and the delegations instead.")]
        [Key(19)]
        public byte? PlanAlignmentId { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The number, starting at 1, of the plan step this run was sent out to serve, taken from the plan revision in force when it was started. Null when PlanAlignmentId is not 1 and on the top level run. The plan step moves to in progress when the run starts and to returned, which is done pending the caller's check, when its report comes back.")]
        [Key(20)]
        public int? PlanStepNumber { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The plan as it stood when a turn ended for any reason other than completing, as JSON: the revision, the reason it was last changed and each step with its number, wording, specialist, stable, check and status (pending, in_progress, done, blocked, skipped or returned). It is what lets the Continue action hand the unfinished plan, with its marks, to the next turn. Only the top level run carries it, and only when the turn ended early and had a plan; null otherwise.")]
        [Key(21)]
        public string ResumePlanJson { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A short digest of the evidence a turn had gathered when it ended for any reason other than completing: the tool calls that were made and the head of what each returned or why it failed, and the first lines of what each specialist reported. It is built from the record of the turn by code and not written by the model, and it is capped in length. The next turn started by the Continue action receives it so that work already done is not repeated. Only the top level run carries it; null when the turn completed or gathered nothing.")]
        [Key(22)]
        public string ResumeDigest { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "On the top level run of a turn that was started by the Continue action, the Id of the earlier top level run whose plan and evidence digest it picked up. A run that is named here has been continued, so it is not offered for continuing again. Null on every other run.")]
        [Key(23)]
        public int? ResumeFromRunId { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How well the turn was going the last time it was graded, on the top level run only: 1 OnTrack, 2 Watching (a limit is more than half used, a drift signal fired, a health badge was earned or the effort was heavy) or 3 OffTrack (a limit is nearly used up, two drift signals fired together, or the turn was ended for moving away from the request). It is graded by code from the facts of the turn, with no model call, each time the turn changes and once more when it ends, so on a finished turn it is the grade at the end. It only informs and never stops or steers a turn. Null on turns from before it was recorded, where the monitor works the grade out from the turn's rows instead.")]
        [Key(24)]
        public byte? HealthLevelId { get; set; }

        [Column(Order = 26)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How proportionate the effort the turn used was the last time it was graded, on the top level run only: 1 Proportionate, 2 Heavy or 3 Extreme. It is judged from documentation searches, tool calls and specialists sent out, calls that repeated an earlier one or brought nothing new, calls made after there was enough evidence to answer, specialists beyond what the plan has steps for, and tokens spent for each piece of evidence, against the thresholds in the Staying on trail settings. A turn can reach the right answer and still be Extreme. Null on turns from before it was recorded.")]
        [Key(25)]
        public byte? HealthEffortId { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The worst grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthLevelId. A turn that was Off track and then recovered shows Off track here and On track or Watching in HealthLevelId. Null on turns from before it was recorded.")]
        [Key(26)]
        public byte? PeakHealthLevelId { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The heaviest effort grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthEffortId. Null on turns from before it was recorded.")]
        [Key(27)]
        public byte? PeakHealthEffortId { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The process instance whose agent step started the turn, on the top level run only, so the Ask Jooby conversations page can link back to the process and the process can link to its run. Null when a person asked in the chat, and on turns from before it was recorded. It is the Id of the ProcessInstance row, with no foreign key because a process instance is erased independently of the conversation, which is retained.")]
        [Key(28)]
        public long? ProcessInstanceId { get; set; }

        [Column(Order = 30)]
        [ColumnType("character varying(16)")]
        [Nullable]
        [ColumnComment(
            "A short fingerprint of the prompt additions of the tenant that were in force when the turn started, so a change in behaviour can be traced to a change in guidance. Only the top level run of a turn carries one. Null when the tenant had no active additions, and for turns from before this was recorded.")]
        [Key(29)]
        public string PromptAdditionsHash { get; set; }
    }
}