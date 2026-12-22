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

using Jube.Dto.Repository.CaseWorkflowAction;
using Jube.Dto.Repository.CaseWorkflowDisplay;
using Jube.Dto.Repository.CaseWorkflowFilter;
using Jube.Dto.Repository.CaseWorkflowForm;
using Jube.Dto.Repository.CaseWorkflowMacro;
using Jube.Dto.Repository.ProcessHook;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.CaseWorkflowStatus;
using Jube.Dto.Repository.CaseWorkflowXPath;
using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Interfaces;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseWorkflow
{
    [FormChild(typeof(CaseWorkflowStatusDto), Label = "Status", Hub = "", Order = 10)]
    [FormChild(typeof(CaseWorkflowXPathDto), Label = "XPath", Hub = "", Order = 20, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(CaseWorkflowFormDto), Label = "Form", Hub = "", Order = 30, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(CaseWorkflowActionDto), Label = "Action", Hub = "", Order = 40, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(CaseWorkflowDisplayDto), Label = "Display", Hub = "", Order = 50, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(CaseWorkflowMacroDto), Label = "Macro", Hub = "", Order = 60, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(CaseWorkflowFilterDto), Label = "Filter", Hub = "", Order = 70, ListKey = "CasesWorkflowId")]
    [FormChild(typeof(ProcessHookDto), Label = "Case events", Hub = "", Order = 100)]
    [FormChild(typeof(ProcessBindingDto), Label = "Process decisions", Hub = "", Order = 110)]
    [FormEndpoint("CaseWorkflow")]
    [FormRoles]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Visualisation", Order = 20)]
    [FormGroup("Graph", Order = 25)]
    [FormGroup("Risk", Order = 30)]
    [FormGroup("Ranking", Order = 35)]
    [FormGroup("ServiceLevel", Order = 40, Label = "Service Level")]
    [FormGroup("Narrative", Order = 45)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class CaseWorkflowDto : IUpdated, IActivatable, ILockable
    {
        [Description("Identifier of the Model this Case Workflow belongs to. Set from the parent Model context; " +
                     "not user-editable.")]
        [Key(0)]
        public int EntityAnalysisModelId { get; set; }

        [Description("Display name of the Case Workflow, shown to investigators for navigation. Unique within " +
                     "the Model (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Card fraud investigation")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Case Workflow is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(2)]
        public string? Description { get; set; }

        [Description("When true, the Case Workflow participates in case creation -- new cases can be raised " +
                     "against it.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [ListColumn(Order = 20, Title = "Active")]
        [Key(3)]
        public bool Active { get; set; }

        [Description("When true, the case is locked to read-only and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [Key(4)]
        public bool Locked { get; set; }

        [Description("When true, cases raised against this workflow present a visualisation built from the " +
                     "case's transaction payload.")]
        [FormField(Group = "Visualisation", Order = 10, Widget = "switch")]
        [Key(5)]
        public bool EnableVisualisation { get; set; }

        [Description("Identifier of the Visualisation Registry entry to present. Required when " +
                     "EnableVisualisation is true.")]
        [FormField(Group = "Visualisation", Order = 20, Widget = "select")]
        [VisibleWhen(nameof(EnableVisualisation), true)]
        [RequiredWhen(nameof(EnableVisualisation), true)]
        [Lookup("/api/VisualisationRegistry", TextField = "name", ValueField = "guid")]
        [Key(6)]
        public Guid VisualisationRegistryGuid { get; set; }

        [Description("When true, cases raised against this workflow show a Network section: the graph of the " +
                     "chosen Graph Registry seeded by the case key.")]
        [FormField(Group = "Graph", Order = 10, Widget = "switch")]
        [Key(7)]
        public bool EnableGraph { get; set; }

        [Description("Identifier of the Graph Registry whose network is shown. Required when EnableGraph is true.")]
        [FormField(Group = "Graph", Order = 20, Widget = "select")]
        [VisibleWhen(nameof(EnableGraph), true)]
        [RequiredWhen(nameof(EnableGraph), true)]
        [Lookup("/api/GraphRegistry", TextField = "name", ValueField = "guid")]
        [Key(8)]
        public Guid GraphRegistryGuid { get; set; }

        [Description("Name of the field in the case payload that holds the money involved, such as Amount. The " +
                     "case risk impact reads it to place a Case in a money band. Leave empty when the workflow " +
                     "has no money measure, so that impact rests on typology alone. Chosen from the model's numeric " +
                     "request fields.")]
        [FormField(Group = "Risk", Order = 10, Widget = "select")]
        [Lookup("/api/GetEntityAnalysisModelNumericRequestXPathNamesQuery", TextField = "name", ValueField = "name",
            ParentField = nameof(EntityAnalysisModelId), AllowEmpty = true)]
        [Key(9)]
        public string? ValueField { get; set; }

        [Description("How severe Cases of this workflow are by nature, the typology component of case risk " +
                     "impact: 1 = Minimal, 2 = Low, 3 = Moderate, 4 = High, 5 = Severe. A terrorist financing " +
                     "workflow is 5, structuring 3, low-value first-party fraud 2.")]
        [FormField(Group = "Risk", Order = 20, Widget = "select")]
        [NewDefault(3)]
        [Options(typeof(CaseImpactBand))]
        [Key(10)]
        public int TypologySeverityId { get; set; }

        [Description(
            "Unit of the value that follows: n minutes, h hours, d days. Send FirstViewTargetInterval with FirstViewTargetValue. Service level: how long a new Case may wait before anyone first looks at it, measured from creation to the first peek, skim or fetch. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 10, Label = "First view target", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [NewDefault("n")]
        [Key(34)]
        public string? FirstViewTargetInterval { get; set; }

        [Description(
            "How many FirstViewTargetInterval units. Service level: how long a new Case may wait before anyone first looks at it, measured from creation to the first peek, skim or fetch. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 11, Label = "First view target value", Widget = "number",
            Placeholder = "e.g. 30")]
        [Key(35)]
        public int? FirstViewTargetValue { get; set; }

        [Description(
            "Calculated by the server from FirstViewTargetInterval and FirstViewTargetValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when FirstViewTargetValue is empty, a value here is converted to the pair.")]
        [Key(11)]
        public int? FirstViewTargetMinutes { get; set; }

        [Description(
            "Unit of the value that follows: n minutes, h hours, d days. Send OwnershipTargetInterval with OwnershipTargetValue. Service level: how long a new Case may wait before someone takes ownership by locking it, measured from creation to the first lock. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 20, Label = "Ownership target", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [NewDefault("h")]
        [Key(36)]
        public string? OwnershipTargetInterval { get; set; }

        [Description(
            "How many OwnershipTargetInterval units. Service level: how long a new Case may wait before someone takes ownership by locking it, measured from creation to the first lock. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 21, Label = "Ownership target value", Widget = "number",
            Placeholder = "e.g. 2")]
        [Key(37)]
        public int? OwnershipTargetValue { get; set; }

        [Description(
            "Calculated by the server from OwnershipTargetInterval and OwnershipTargetValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when OwnershipTargetValue is empty, a value here is converted to the pair.")]
        [Key(12)]
        public int? OwnershipTargetMinutes { get; set; }

        [Description(
            "Unit of the value that follows: n minutes, h hours, d days. Send ResolutionTargetInterval with ResolutionTargetValue. Service level: how long a Case may stay open, measured from creation to closure. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 30, Label = "Resolution target", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [NewDefault("d")]
        [Key(38)]
        public string? ResolutionTargetInterval { get; set; }

        [Description(
            "How many ResolutionTargetInterval units. Service level: how long a Case may stay open, measured from creation to closure. Leave the value empty for no target.")]
        [FormField(Group = "ServiceLevel", Order = 31, Label = "Resolution target value", Widget = "number",
            Placeholder = "e.g. 3")]
        [Key(39)]
        public int? ResolutionTargetValue { get; set; }

        [Description(
            "Calculated by the server from ResolutionTargetInterval and ResolutionTargetValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when ResolutionTargetValue is empty, a value here is converted to the pair.")]
        [Key(13)]
        public int? ResolutionTargetMinutes { get; set; }

        [Description("Case ranking: damping from 0 (exclusive) to 1 applied to every piece of evidence that moves " +
                     "a Case's likelihood. Lower trusts the evidence less. Leave empty for the environment default " +
                     "of 0.7.")]
        [FormField(Group = "Ranking", Order = 10, Label = "Evidence trust", Widget = "number",
            Placeholder = "environment default")]
        [Key(14)]
        public double? RiskKappa { get; set; }

        [Description("Case ranking: the weight from 0 to 1 given to evidence that shares inputs with stronger " +
                     "evidence in the same group; 1 counts it in full and 0 ignores it. Leave empty for the " +
                     "environment default of 0.3.")]
        [FormField(Group = "Ranking", Order = 20, Label = "Overlap discount", Widget = "number",
            Placeholder = "environment default")]
        [Key(15)]
        public double? RiskRho { get; set; }

        [Description("Case ranking: how many imaginary Cases at the prior rate pull each estimate towards it, so " +
                     "that a few real Cases cannot swing it. Higher is more cautious. Leave empty for the " +
                     "environment default of 20.")]
        [FormField(Group = "Ranking", Order = 30, Label = "Prior cases", Widget = "number",
            Placeholder = "environment default")]
        [Key(16)]
        public double? RiskPriorStrength { get; set; }

        [Description("Case ranking: the confirmed rate assumed before this workflow has closed Cases with " +
                     "outcomes, from 0.001 to 0.999. Leave empty for the environment default of 0.08.")]
        [FormField(Group = "Ranking", Order = 40, Label = "Prior confirmed rate", Widget = "number",
            Placeholder = "environment default")]
        [Key(17)]
        public double? RiskBaseRatePrior { get; set; }

        [Description(
            "Unit of the value that follows: d days, m months, y years. Send RiskDeadlineLaneInterval with RiskDeadlineLaneValue. Case ranking: how long before a diary deadline a Case moves into the deadline near lane, up to 365 days. Leave the value empty for the environment default of 2 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Ranking", Order = 50, Label = "Deadline near window", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Day, IntervalUnit.Month, IntervalUnit.Year)]
        [NewDefault("d")]
        [Key(40)]
        public string? RiskDeadlineLaneInterval { get; set; }

        [Description(
            "How many RiskDeadlineLaneInterval units. Case ranking: how long before a diary deadline a Case moves into the deadline near lane, up to 365 days. Leave the value empty for the environment default of 2 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Ranking", Order = 51, Label = "Deadline near window value", Widget = "number",
            Placeholder = "default 2")]
        [Key(41)]
        public int? RiskDeadlineLaneValue { get; set; }

        [Description(
            "Calculated by the server from RiskDeadlineLaneInterval and RiskDeadlineLaneValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when RiskDeadlineLaneValue is empty, a value here is converted to the pair.")]
        [Key(18)]
        public int? RiskDeadlineLaneDays { get; set; }

        [Description(
            "Unit of the value that follows: h hours, d days, m months, y years. Send RiskKeyHistoryHalfLifeInterval with RiskKeyHistoryHalfLifeValue. Case ranking: the age at which earlier closed Cases on the same case key count for half as much, up to 3650 days. Leave the value empty for the environment default of 180 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Ranking", Order = 60, Label = "Key history half life", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Hour, IntervalUnit.Day, IntervalUnit.Month, IntervalUnit.Year)]
        [NewDefault("d")]
        [Key(42)]
        public string? RiskKeyHistoryHalfLifeInterval { get; set; }

        [Description(
            "How many RiskKeyHistoryHalfLifeInterval units. Case ranking: the age at which earlier closed Cases on the same case key count for half as much, up to 3650 days. Leave the value empty for the environment default of 180 days. A month counts as 30 days and a year as 365 days.")]
        [FormField(Group = "Ranking", Order = 61, Label = "Key history half life value", Widget = "number",
            Placeholder = "default 180")]
        [Key(43)]
        public int? RiskKeyHistoryHalfLifeValue { get; set; }

        [Description(
            "Calculated by the server from RiskKeyHistoryHalfLifeInterval and RiskKeyHistoryHalfLifeValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when RiskKeyHistoryHalfLifeValue is empty, a value here is converted to the pair.")]
        [Key(19)]
        public double? RiskKeyHistoryHalfLifeDays { get; set; }

        [Description("Case ranking: five increasing comma separated weights, one for each impact band from " +
                     "Minimal to Severe, that multiply likelihood into expected harm. Leave empty for the " +
                     "environment default of 1,3,10,30,100.")]
        [FormField(Group = "Ranking", Order = 70, Placeholder = "default 1,3,10,30,100")]
        [Key(20)]
        public string? RiskImpactWeights { get; set; }

        [Description("Case ranking: four increasing comma separated Case values that separate the five money " +
                     "bands of impact. Leave empty for the environment default of 5000,100000,1000000,10000000.")]
        [FormField(Group = "Ranking", Order = 80, Placeholder = "default 5000,100000,1000000,10000000")]
        [Key(21)]
        public string? RiskMoneyBands { get; set; }

        [Description("Case ranking: the share, from 0 to 0.5, of this workflow's low-priority Cases that are picked " +
                     "at random for a quality review, so that the ranking is checked against cases it would " +
                     "never have put in front of an analyst. 0 turns sampling off. Leave empty for the " +
                     "environment default of 0.05.")]
        [FormField(Group = "Ranking", Order = 90, Widget = "number", Placeholder = "default 0.05")]
        [Key(22)]
        public double? RiskQaSampleRate { get; set; }

        [Description("Service level: how many Cases each analyst aims to close in a day, from 1 to 1000. It " +
                     "drives the daily progress ring and the streak of days the goal was met on the Cases page. " +
                     "Leave empty for no goal, in which case a streak is a run of days with at least one Case closed.")]
        [FormField(Group = "ServiceLevel", Order = 40, Placeholder = "e.g. 25")]
        [Key(23)]
        public int? DailyGoal { get; set; }

        [Description("Case narrative: when true, a background job writes an AskJooby narrative note for each open " +
                     "Case in this workflow, about hourly, whenever the facts of the Case (activations, journal " +
                     "transactions, notes and status) have changed since the previous narrative. Each narrative is " +
                     "a new version of the one before and never replaces anything an analyst wrote. Requires AskJooby " +
                     "and the case narrative user to be configured; leave off to write none.")]
        [FormField(Group = "Narrative", Order = 10, Widget = "switch")]
        [Key(24)]
        public bool EnableNarrative { get; set; }

        [Description("Server-assigned globally-unique identifier of this Case Workflow, referenced by cases and " +
                     "activation rules. Read-only.")]
        [Key(25)]
        public Guid Guid { get; set; }

        [Description("Server-assigned identifier. Read-only; required when updating an existing Case Workflow.")]
        [Key(26)]
        public int Id { get; set; }

        [Description("Server-assigned creation timestamp. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [Key(27)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("Server-assigned user who created this Case Workflow. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(28)]
        public string? CreatedUser { get; set; }

        [Description("Server-assigned user who most recently updated this Case Workflow. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [Key(29)]
        public string? UpdatedUser { get; set; }

        [Description("Server-assigned timestamp of the most recent update. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(30)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number, incremented on every update. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(31)]
        public int Version { get; set; }

        [Description("Server-assigned user who soft-deleted this Case Workflow, if any. Read-only.")]
        [Key(32)]
        public string? DeletedUser { get; set; }

        [Description("Server-assigned timestamp this Case Workflow was soft-deleted, if any. Read-only.")]
        [Key(33)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}