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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A case raised against one archived invocation and worked by a human, identified by CaseKey and CaseKeyValue -- the search key name and the value it was raised against, and the pair every case lookup tool (CaseByCaseKeyValueGet, CaseNoteListByCaseKeyValue, CaseEventByCaseKeyValueGet, CaseFileListByCaseKeyValue and the rest) is addressed by. This identity lives here, not on CaseWorkflow. Beyond the identity: who has it locked, where it sits in the open and closed cycle, its rating, its diary date, and the workflow and status it belongs to. The payload is denormalised into Json so a case can be read without the archive.")]
    [PrimaryKeyConstraint("PK_Case")]
    [TableIndex("Case_CaseKey_CaseKeyValue_CaseWorkflowGuid_idx", ["CaseKey", "CaseKeyValue", "CaseWorkflowGuid"],
        Predicate = "\"ClosedStatusId\" IN (0, 1, 2, 4)")]
    [TableIndex("IX_Case_CaseKeyValue_Trgm", ["CaseKeyValue gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_Case_CaseWorkflowGuid", ["CaseWorkflowGuid"])]
    [TableIndex("IX_Case_CaseWorkflowGuid_ActivationRuleGuid",
        ["CaseWorkflowGuid", "EntityAnalysisModelActivationRuleGuid"])]
    [TableIndex("IX_Case_CaseWorkflowStatusGuid", ["CaseWorkflowStatusGuid"])]
    [TableIndex("IX_Case_ClosedDate_Closed", ["ClosedDate"], Predicate = "\"ClosedStatusId\" = 3")]
    [TableIndex("IX_Case_EntityAnalysisModelInstanceEntryGuid", ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_Case_Json", ["Json"], Method = "gin")]
    [TableIndex("IX_Case_Key_Value_Workflow_Closed", ["CaseKey", "CaseKeyValue", "CaseWorkflowGuid", "ClosedStatusId"])]
    [TableIndex("IX_Case_LegalHold", ["Id"], Predicate = "\"LegalHold\" = 1")]
    [TableIndex("IX_Case_RiskCheckedDate_Open", ["RiskCheckedDate NULLS FIRST"],
        Predicate = "\"ClosedStatusId\" IN (0, 1)")]
    [TableIndex("IX_Case_SimilarityDue", ["SimilarityCheckedDate NULLS FIRST", "Id"],
        Predicate =
            "\"SimilarityCheckedDate\" IS NULL OR COALESCE(\"ClosedStatusId\", 0) IN (0, 1) OR \"ClosedDate\" > \"SimilarityCheckedDate\"")]
    [TableIndex("IX_Case_Workflow_ClosedDate", ["CaseWorkflowGuid", "ClosedDate"],
        Predicate = "\"ClosedDate\" IS NOT NULL")]
    [TableIndex("IX_Case_Workflow_Created", ["CaseWorkflowGuid", "CreatedDate"])]
    [TableIndex("IX_Case_Workflow_Deadline", ["CaseWorkflowGuid", "RiskNextDeadlineDate"],
        Predicate = "\"ClosedStatusId\" IN (0, 1)")]
    [TableIndex("IX_Case_Workflow_Diary_Open", ["CaseWorkflowGuid", "DiaryDate"],
        Predicate = "\"ClosedStatusId\" IN (0, 1) AND \"Diary\" = 1")]
    [TableIndex("IX_Case_Workflow_LockedUser_Open", ["CaseWorkflowGuid", "LockedUser"],
        Predicate = "\"ClosedStatusId\" IN (0, 1) AND \"Locked\" = 1")]
    [TableIndex("IX_Case_Workflow_Open", ["CaseWorkflowGuid", "CreatedDate"],
        Predicate = "\"ClosedStatusId\" IN (0, 1)")]
    [TableIndex("IX_Case_Workflow_Triage",
        ["CaseWorkflowGuid", "RiskLaneId", "RiskPriority DESC NULLS LAST", "CreatedDate", "Id"],
        Predicate = "\"ClosedStatusId\" IN (0, 1)")]
    public class Case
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
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? DiaryDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(6)]
        public byte? Locked { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string LockedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? LockedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Where the case stands in the open and closed cycle. 0=Open, 1=Suspend Open, 2=Suspend Closed, 3=Closed, 4=Suspend Bypass. Only 3 is closed, and it is the only value that sets ClosedDate and ClosedUser; a case at 0, 1, 2 or 4 is still outstanding and counts towards the existing case checks. A case may only be moved to 3 from 0, 1 or 2.")]
        [Key(9)]
        public byte? ClosedStatusId { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? ClosedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string ClosedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CaseKey { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(13)]
        public byte? Diary { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DiaryUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? Rating { get; set; }

        [Column(Order = 14)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(16)]
        public string Json { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(18)]
        public byte? LastClosedStatus { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? ClosedStatusMigrationDate { get; set; }

        [Association(ThisKey = "CaseWorkflowGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(20)]
        public CaseWorkflow CaseWorkflow { get; set; }

        [Association(ThisKey = "CaseWorkflowStatusGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(21)]
        public CaseWorkflowStatus CaseWorkflowStatus { get; set; }

        [Column(Order = 21)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The activation rule whose firing created the case, so that the precision of that rule against closed cases can be measured when the case risk is assessed. Null for cases created before this column existed and for cases not created by an activation rule.")]
        [Key(22)]
        public Guid? EntityAnalysisModelActivationRuleGuid { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the case risk worker last evaluated this case (UTC), whether or not that evaluation changed anything and so wrote a new assessment. Null means the case has not been evaluated since it was created or changed, which is what makes the worker pick it up first. Closed cases are never evaluated again.")]
        [Key(23)]
        public DateTime? RiskCheckedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "What the diary on an open case is for, read only while Diary is 1. 1 Review, an ordinary reminder; 2 Customer response, a deadline for the customer to answer; 3 Regulatory deadline, a mandatory clock that puts the case in the Mandatory lane; 4 Payment hold, a held payment that decides at the diary date and puts the case in the Live money lane.")]
        [Key(24)]
        public byte DiaryTypeId { get; set; } = 1;

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Why the case ranking must be recomputed ahead of the next sweep, using the same codes as CaseRiskAssessment.TriggerId: 5 Diary or lane threshold, 9 Risk model changed. Set by whatever asks for the recompute and cleared by the case risk worker when it has assessed the case. Null means no recompute is waiting.")]
        [Key(25)]
        public byte? RiskRecheckTriggerId { get; set; }

        [Column(SkipOnUpdate = true, Order = 25)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Whether the case was picked at random for a quality review. 0 not yet decided, 1 decided against, 2 picked. The decision is made once, the first time the case is assessed while it is low priority, so the sampled share stays at the configured rate. A picked case is ordered ahead of ordinary cases until it closes.")]
        [Key(26)]
        public byte QaSampleStatusId { get; set; }

        [Column(SkipOnUpdate = true, Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the case was picked for a quality review. Null when it was not.")]
        [Key(27)]
        public DateTime? QaSampleDate { get; set; }

        [Column(SkipOnUpdate = true, Order = 27)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "The UTC time at which the last reconcile of the checklist of the case began, not ended, so that an event arriving while it ran leaves the case stale. Null means the checklist has never been reconciled and is reconciled on the next read.")]
        [Key(28)]
        public DateTime? ChecklistReconciledDate { get; set; }

        [Column(SkipOnUpdate = true, Order = 28)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "Set to the current UTC time whenever something happens to the case that could change which checklist items are shown: any case timeline event other than the checklist's own, and a new activation attached to an existing case. The case is stale, and its checklist is reconciled the next time it is read, when this is later than ChecklistReconciledDate. Only a timestamp is written on the hot path; no show condition runs.")]
        [Key(29)]
        public DateTime? ChecklistStaleDate { get; set; }

        [Column(SkipOnUpdate = true, Order = 29)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The lane of the latest risk assessment of the case, copied from CaseRiskAssessment when an assessment is written so that the Cases page can order and filter by it from an index. CaseRiskAssessment remains the history.")]
        [Key(30)]
        public byte? RiskLaneId { get; set; }

        [Column(SkipOnUpdate = true, Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The Priority of the latest risk assessment, copied as RiskLaneId is.")]
        [Key(31)]
        public int? RiskPriority { get; set; }

        [Column(SkipOnUpdate = true, Order = 31)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The likelihood probability of the latest risk assessment, copied as RiskLaneId is.")]
        [Key(32)]
        public double? RiskLikelihoodProbability { get; set; }

        [Column(SkipOnUpdate = true, Order = 32)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("The next deadline of the latest risk assessment (UTC), copied as RiskLaneId is.")]
        [Key(33)]
        public DateTime? RiskNextDeadlineDate { get; set; }

        [Column(SkipOnUpdate = true, Order = 33)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The money value the latest risk assessment weighed, from its impact components, copied as RiskLaneId is.")]
        [Key(34)]
        public double? RiskValue { get; set; }

        [Column(SkipOnUpdate = true, Order = 34)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Sequence of the CaseRiskAssessment row the Risk columns were copied from; null until the case has been assessed.")]
        [Key(35)]
        public int? RiskSequence { get; set; }

        [Column(Order = 35)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (CaseCloseReason) of why the case was closed, chosen by the analyst at close: 1 False positive known customer activity, 2 False positive rule too broad, 3 Duplicate of another case, 4 Insufficient evidence, 5 Suspicion confirmed and reported, 6 Fraud confirmed loss prevented, 7 Customer contacted and explained, 8 Other. Null when the case is open or was closed without a reason. Cleared when the case is reopened.")]
        [Key(36)]
        public byte? ClosedReasonId { get; set; }

        [Column(Order = 36)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the analyst entered with the close reason. Null when the case is open. Cleared when the case is reopened.")]
        [Key(37)]
        public string ClosedReasonNote { get; set; }

        [Column(SkipOnUpdate = true, Order = 37)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Flag (1 true, 0 false). While 1 the retention purge never removes the archived transaction the case was raised from, whatever its age.")]
        [Key(38)]
        public byte? LegalHold { get; set; }

        [Column(SkipOnUpdate = true, Order = 38)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("Why the case is under legal hold, required when the hold is set.")]
        [Key(39)]
        public string LegalHoldReason { get; set; }

        [Column(SkipOnUpdate = true, Order = 39)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who last set or cleared the legal hold.")]
        [Key(40)]
        public string LegalHoldUser { get; set; }

        [Column(SkipOnUpdate = true, Order = 40)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the legal hold was last set or cleared (UTC).")]
        [Key(41)]
        public DateTime? LegalHoldDate { get; set; }

        [Column(SkipOnUpdate = true, Order = 41)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the similarity sweep last rebuilt the similarity vector of the case, in UTC. Null means it has never been built. An open case is rebuilt again once this is old; a closed case is rebuilt once after it closes and then left alone.")]
        [Key(42)]
        public DateTime? SimilarityCheckedDate { get; set; }
    }
}