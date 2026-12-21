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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A case workflow: the container that defines how cases raised from one entity analysis model are presented and worked, including the statuses, actions, filters, forms, macros and displays that hang from it. This is the workflow definition, not a case itself, and it carries no CaseKey or CaseKeyValue of its own -- that identity lives on Case, one row per actual case, each pointing back here by CaseWorkflowGuid.")]
    [PrimaryKeyConstraint("PK_CaseWorkflow")]
    [ForeignKeyConstraint("FK_CaseWorkflow_EntityAnalysisModelId_EntityAnalysisModel_Id", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflow_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflow_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_CaseWorkflow_EntityAnalysisModelId_Deleted", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_CaseWorkflow_Guid", ["Guid"])]
    [TableIndex("IX_CaseWorkflow_ImportId", ["ImportId"])]
    [TableIndex("IX_CaseWorkflow_VisualisationRegistryGuid", ["VisualisationRegistryGuid"])]
    [TableIndex("UX_CaseWorkflow_EntityAnalysisModelId_Name", ["EntityAnalysisModelId", "(lower(\"Name\"))"],
        Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class CaseWorkflow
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Carried from the baseline schema and dead: no code path reads or writes it. The statuses a workflow offers are rows in CaseWorkflowStatus, keyed by CaseWorkflowId, and a case holds its own status as Case.CaseWorkflowStatusId.")]
        [Key(3)]
        public int? CaseStatusId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(13)]
        public Guid VisualisationRegistryGuid { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public byte? EnableVisualisation { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? Version { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(17)]
        public IEnumerable<CaseWorkflowAction> CaseWorkflowAction { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(18)]
        public IEnumerable<CaseWorkflowDisplay> CaseWorkflowDisplay { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(19)]
        public IEnumerable<CaseWorkflowFilter> CaseWorkflowFilter { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(20)]
        public IEnumerable<CaseWorkflowForm> CaseWorkflowForm { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(21)]
        public IEnumerable<CaseWorkflowMacro> CaseWorkflowMacro { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(22)]
        public IEnumerable<CaseWorkflowStatus> CaseWorkflowStatus { get; set; }

        [Association(ThisKey = "Id", OtherKey = "CaseWorkflowId", CanBeNull = true)]
        [Key(23)]
        public IEnumerable<CaseWorkflowXPath> CaseWorkflowXPath { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(24)]
        public TenantRegistry TenantRegistry { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(25)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 18)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(26)]
        public Guid Guid { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(27)]
        public int? ImportId { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Name of the field in the case payload that holds the money involved, such as Amount. The case risk impact reads it to place the case in a money band; null means the workflow has no money measure and impact rests on typology alone.")]
        [Key(29)]
        public string ValueField { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("3")]
        [ColumnComment(
            "How severe cases of this workflow are by nature, the typology component of case risk impact. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. A terrorist financing workflow is 5, structuring 3, low-value first-party fraud 2.")]
        [Key(30)]
        public byte TypologySeverityId { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from FirstViewTargetInterval and FirstViewTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before anyone first looks at it. Null means no target. Measured from case creation to the first peek, skim or fetch.")]
        [Key(31)]
        public int? FirstViewTargetMinutes { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from OwnershipTargetInterval and OwnershipTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before someone takes ownership by locking it. Null means no target. Measured from case creation to the first lock.")]
        [Key(32)]
        public int? OwnershipTargetMinutes { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from ResolutionTargetInterval and ResolutionTargetValue on every write; kept for queries. Service level: the most minutes a case may stay open from creation to closure. Null means no target.")]
        [Key(33)]
        public int? ResolutionTargetMinutes { get; set; }

        [Column(Order = 26)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Case ranking: damping applied to every piece of evidence moving a case likelihood, between 0 and 1. Null uses the environment default CaseRiskKappa.")]
        [Key(34)]
        public double? RiskKappa { get; set; }

        [Column(Order = 27)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Case ranking: the weight, between 0 and 1, given to evidence that shares inputs with stronger evidence. Null uses the environment default CaseRiskRho.")]
        [Key(35)]
        public double? RiskRho { get; set; }

        [Column(Order = 28)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Case ranking: how many imaginary cases at the prior base rate pull every estimate towards it. Null uses the environment default CaseRiskPriorStrength.")]
        [Key(36)]
        public double? RiskPriorStrength { get; set; }

        [Column(Order = 29)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Case ranking: the confirmed rate assumed before the workflow has closed cases with outcomes, between 0.001 and 0.999. Null uses the environment default CaseRiskBaseRatePrior.")]
        [Key(37)]
        public double? RiskBaseRatePrior { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from RiskDeadlineLaneInterval and RiskDeadlineLaneValue on every write; kept for queries. Case ranking: how many days before a diary deadline a case moves into the deadline near lane. Null uses the environment default CaseRiskDeadlineLaneDays.")]
        [Key(38)]
        public int? RiskDeadlineLaneDays { get; set; }

        [Column(Order = 31)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from RiskKeyHistoryHalfLifeInterval and RiskKeyHistoryHalfLifeValue on every write; kept for queries. Case ranking: the age in days at which earlier closed cases on the same case key count for half as much. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.")]
        [Key(39)]
        public double? RiskKeyHistoryHalfLifeDays { get; set; }

        [Column(Order = 32)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment(
            "Case ranking: five increasing comma separated weights, one per impact band from Minimal to Severe, multiplying likelihood into expected harm. Null uses the environment default CaseRiskImpactWeights.")]
        [Key(40)]
        public string RiskImpactWeights { get; set; }

        [Column(Order = 33)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment(
            "Case ranking: four increasing comma separated case values that separate the five money bands of impact. Null uses the environment default CaseRiskMoneyBands.")]
        [Key(41)]
        public string RiskMoneyBands { get; set; }

        [Column(Order = 34)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Case ranking: the share, from 0 to 0.5, of the workflow's low-priority cases picked at random for a quality review. 0 turns sampling off. Null uses the environment default CaseRiskQaSampleRate.")]
        [Key(42)]
        public double? RiskQaSampleRate { get; set; }

        [Column(Order = 35)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many cases each analyst aims to close in a UTC day, from 1 to 1000. It drives the daily progress ring and the streak of days the goal was met on the Cases page. Null means no goal, and a streak is then a run of days with at least one case closed.")]
        [Key(43)]
        public int? DailyGoal { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1, the background job writes an AskJooby narrative note for each open Case in this workflow, about hourly, whenever the case facts have changed since the last one.")]
        [Key(44)]
        public byte? EnableNarrative { get; set; }

        [Column(Order = 37)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The GraphRegistry whose network is shown on cases of this workflow, seeded by the case key. Required when EnableGraph is 1.")]
        [Key(45)]
        public Guid GraphRegistryGuid { get; set; }

        [Column(Order = 38)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the case page shows the Network section for cases of this workflow.")]
        [Key(46)]
        public byte? EnableGraph { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "CaseWorkflowGuid", CanBeNull = false)]
        [Key(28)]
        public CaseWorkflowRole CaseWorkflowRole { get; set; }

        [Column(Order = 39)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Case Workflow is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(47)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [IgnoreMember]
        public int? InheritedId { get; set; }

        [Column(Order = 40)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the first view target: n minutes, h hours, d days. Read with FirstViewTargetValue.")]
        [Key(48)]
        public string FirstViewTargetInterval { get; set; }

        [Column(Order = 41)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many FirstViewTargetInterval units the first view target lasts. Null means no target.")]
        [Key(49)]
        public int? FirstViewTargetValue { get; set; }

        [Column(Order = 42)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the ownership target: n minutes, h hours, d days. Read with OwnershipTargetValue.")]
        [Key(50)]
        public string OwnershipTargetInterval { get; set; }

        [Column(Order = 43)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many OwnershipTargetInterval units the ownership target lasts. Null means no target.")]
        [Key(51)]
        public int? OwnershipTargetValue { get; set; }

        [Column(Order = 44)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the resolution target: n minutes, h hours, d days. Read with ResolutionTargetValue.")]
        [Key(52)]
        public string ResolutionTargetInterval { get; set; }

        [Column(Order = 45)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many ResolutionTargetInterval units the resolution target lasts. Null means no target.")]
        [Key(53)]
        public int? ResolutionTargetValue { get; set; }

        [Column(Order = 46)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Unit of the deadline near window: d days, m months of 30 days, y years of 365 days. Read with RiskDeadlineLaneValue.")]
        [Key(54)]
        public string RiskDeadlineLaneInterval { get; set; }

        [Column(Order = 47)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many RiskDeadlineLaneInterval units the deadline near window lasts. Null uses the environment default CaseRiskDeadlineLaneDays.")]
        [Key(55)]
        public int? RiskDeadlineLaneValue { get; set; }

        [Column(Order = 48)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Unit of the key history half life: h hours, d days, m months of 30 days, y years of 365 days. Read with RiskKeyHistoryHalfLifeValue.")]
        [Key(56)]
        public string RiskKeyHistoryHalfLifeInterval { get; set; }

        [Column(Order = 49)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many RiskKeyHistoryHalfLifeInterval units the key history half life lasts. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.")]
        [Key(57)]
        public int? RiskKeyHistoryHalfLifeValue { get; set; }
    }
}