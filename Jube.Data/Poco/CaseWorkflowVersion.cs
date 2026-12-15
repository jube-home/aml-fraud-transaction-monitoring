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
        "Audit history for CaseWorkflow. On update the superseded CaseWorkflow row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowId points back at the live row. See CaseWorkflow for what the columns mean.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowVersion")]
    [ForeignKeyConstraint("FK_CaseWorkflowVersion_CaseWorkflowId_CaseWorkflow_Id", ["CaseWorkflowId"], "CaseWorkflow",
        ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowVersion_EntityAnalysisModelId_EntityAnalysisMode", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_CaseWorkflowVersion_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_CaseWorkflowVersion_CaseWorkflowId", ["CaseWorkflowId"])]
    public class CaseWorkflowVersion
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? CaseWorkflowId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Carried from the baseline schema and dead: no code path reads or writes it. The statuses a workflow offers are rows in CaseWorkflowStatus, keyed by CaseWorkflowId, and a case holds its own status as Case.CaseWorkflowStatusId.")]
        [Key(4)]
        public int? CaseStatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(5)]
        public byte? Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(6)]
        public byte? Locked { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string UpdatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? VisualisationRegistryId { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? EnableVisualisation { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? Version { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.ValueField.")]
        [Key(18)]
        public string ValueField { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("3")]
        [ColumnComment(
            "Version history copy of CaseWorkflow.TypologySeverityId. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe.")]
        [Key(19)]
        public byte TypologySeverityId { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.FirstViewTargetMinutes.")]
        [Key(20)]
        public int? FirstViewTargetMinutes { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.OwnershipTargetMinutes.")]
        [Key(21)]
        public int? OwnershipTargetMinutes { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.ResolutionTargetMinutes.")]
        [Key(22)]
        public int? ResolutionTargetMinutes { get; set; }

        [Column(Order = 26)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskKappa.")]
        [Key(23)]
        public double? RiskKappa { get; set; }

        [Column(Order = 27)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskRho.")]
        [Key(24)]
        public double? RiskRho { get; set; }

        [Column(Order = 28)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskPriorStrength.")]
        [Key(25)]
        public double? RiskPriorStrength { get; set; }

        [Column(Order = 29)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskBaseRatePrior.")]
        [Key(26)]
        public double? RiskBaseRatePrior { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskDeadlineLaneDays.")]
        [Key(27)]
        public int? RiskDeadlineLaneDays { get; set; }

        [Column(Order = 31)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeDays.")]
        [Key(28)]
        public double? RiskKeyHistoryHalfLifeDays { get; set; }

        [Column(Order = 32)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskImpactWeights.")]
        [Key(29)]
        public string RiskImpactWeights { get; set; }

        [Column(Order = 33)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskMoneyBands.")]
        [Key(30)]
        public string RiskMoneyBands { get; set; }

        [Column(Order = 34)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskQaSampleRate.")]
        [Key(31)]
        public double? RiskQaSampleRate { get; set; }

        [Column(Order = 35)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.DailyGoal.")]
        [Key(32)]
        public int? DailyGoal { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.EnableNarrative.")]
        [Key(33)]
        public byte? EnableNarrative { get; set; }

        [Column(Order = 37)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.GraphRegistryGuid.")]
        [Key(34)]
        public Guid GraphRegistryGuid { get; set; }

        [Column(Order = 38)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.EnableGraph.")]
        [Key(35)]
        public byte? EnableGraph { get; set; }

        [Column(Order = 39)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Case Workflow carried at the moment this superseded version was copied out of the live row in CaseWorkflow.")]
        [Key(36)]
        public string Description { get; set; }

        [Column(Order = 40)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(37)]
        public Guid VisualisationRegistryGuid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [IgnoreMember]
        public int? InheritedId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [IgnoreMember]
        public Guid? Guid { get; set; }

        [Column(Order = 41)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.FirstViewTargetInterval.")]
        [Key(38)]
        public string FirstViewTargetInterval { get; set; }

        [Column(Order = 42)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.FirstViewTargetValue.")]
        [Key(39)]
        public int? FirstViewTargetValue { get; set; }

        [Column(Order = 43)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.OwnershipTargetInterval.")]
        [Key(40)]
        public string OwnershipTargetInterval { get; set; }

        [Column(Order = 44)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.OwnershipTargetValue.")]
        [Key(41)]
        public int? OwnershipTargetValue { get; set; }

        [Column(Order = 45)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.ResolutionTargetInterval.")]
        [Key(42)]
        public string ResolutionTargetInterval { get; set; }

        [Column(Order = 46)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.ResolutionTargetValue.")]
        [Key(43)]
        public int? ResolutionTargetValue { get; set; }

        [Column(Order = 47)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskDeadlineLaneInterval.")]
        [Key(44)]
        public string RiskDeadlineLaneInterval { get; set; }

        [Column(Order = 48)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskDeadlineLaneValue.")]
        [Key(45)]
        public int? RiskDeadlineLaneValue { get; set; }

        [Column(Order = 49)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeInterval.")]
        [Key(46)]
        public string RiskKeyHistoryHalfLifeInterval { get; set; }

        [Column(Order = 50)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeValue.")]
        [Key(47)]
        public int? RiskKeyHistoryHalfLifeValue { get; set; }
    }
}