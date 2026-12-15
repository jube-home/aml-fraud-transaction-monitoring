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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using Jube.Dto.Interfaces;
using Jube.Dto.Wire;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.EntityAnalysisModelActivationRule
{
    [FormEndpoint("EntityAnalysisModelActivationRule")]
    [FormApproval]
    [RuleEditor(RuleParseType.ActivationRule, ScriptType = nameof(RuleScriptTypeId),
        Builder = nameof(BuilderRuleScript), BuilderJson = nameof(Json), Coder = nameof(CoderRuleScript))]
    [RuleTools(RuleToolsType.ActivationRule)]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelId), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Rule", Order = 30)]
    [FormGroup("Override", Order = 40)]
    [FormGroup("Case Workflow", Order = 50)]
    [FormGroup("Process", Order = 55)]
    [FormGroup("Response Elevation", Order = 60)]
    [FormGroup("TTL Counter", Order = 80)]
    [FormGroup("Output and Sampling", Order = 90)]
    [FormGroup("Activity", Order = 95)]
    [FormGroup("Audit", Order = 100)]
    [MessagePackObject]
    public class EntityAnalysisModelActivationRuleDto : IUpdated, IActivatable, ILockable, ITreeChild,
        IRuleBuilderJson
    {
        [Description("Identifier of the Model this Activation Rule is registered against. Set from the parent " +
                     "Model context; not user-editable.")]
        [Key(0)]
        public int EntityAnalysisModelId { get; set; }

        [Description(
            "Name of this Activation Rule. Stored as a token, because the engine uses it as a key and rule code can refer to it: " +
            "every character other than a letter, a digit or _ becomes _, so High value is stored as High_value. " +
            "Unique within the Model (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. High_value_cross_border_payment", Token = true)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this Activation Rule is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(49)]
        public string? Description { get; set; }

        [Description("The order of evaluation for this Activation Rule relative to the other Activation Rules on " +
                     "the Model, for the purpose of Activation Rule Chaining -- the outcome of a lower-Priority " +
                     "Activation Rule is available to a higher-Priority one via the invocation context.")]
        [FormField(Group = "Identity", Order = 40, Widget = "number")]
        [NewDefault(0)]
        [Key(2)]
        public double Priority { get; set; }

        [Description("Which rule authoring surface is authoritative for this rule: 1 = visual Builder (requires " +
                     "BuilderRuleScript and Json), 2 = hand-written Coder (requires CoderRuleScript). The two " +
                     "surfaces are mutually exclusive -- only the selected surface's script is required.")]
        [FormField(Group = "Rule", Order = 10)]
        [Key(3)]
        public int RuleScriptTypeId { get; set; }

        [Description("The hand-written Coder-surface source for this rule. Required when RuleScriptTypeId is 2 " +
                     "(Coder); not required when RuleScriptTypeId is 1 (Builder).")]
        [FormField(Group = "Rule", Order = 40)]
        [RequiredWhen(nameof(RuleScriptTypeId), 2)]
        [Key(4)]
        public string? CoderRuleScript { get; set; }

        [Description("When true, this Activation Rule's matches are eligible for override (see the separate " +
                     "Activation Rule Override configuration).")]
        [FormField(Group = "Override", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(5)]
        public bool EnableOverride { get; set; }

        [Description("When true, an Override against this Activation Rule may be of kind Force, which treats " +
                     "the rule as matched for the overridden value without evaluating it, so its Response " +
                     "Elevation and Case both fire. Withheld by default, because forcing a rule " +
                     "raises consequences whereas suppressing one only withholds them.")]
        [FormField(Group = "Override", Order = 20, Widget = "switch")]
        [EnabledWhen(nameof(EnableOverride), true)]
        [NewDefault(false)]
        [Key(6)]
        public bool EnableForce { get; set; }

        [Description("The single Request XPath, of those with Enable Override set, that Overrides against this " +
                     "Activation Rule relate to. An Override bound on any other key is ignored. Leave empty to " +
                     "accept an Override on any override-enabled key, which is only sensible for a rule that " +
                     "is not tied to one field. A rule needing more than one key is two rules.")]
        [FormField(Group = "Override", Order = 30, Placeholder = "e.g. AccountId", Token = true)]
        [EnabledWhen(nameof(EnableOverride), true)]
        [Key(7)]
        public string? OverrideKey { get; set; }

        [Description("When true, a Case is created as a consequence of this Activation Rule matching.")]
        [FormField(Group = "Case Workflow", Order = 10, Widget = "switch", Label = "Cases")]
        [NewDefault(false)]
        [Key(8)]
        public bool EnableCaseWorkflow { get; set; }

        [Description("The Case Workflow the new Case will be assigned to. Required when EnableCaseWorkflow is " +
                     "true.")]
        [FormField(Group = "Case Workflow", Order = 20, Widget = "select")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [RequiredWhen(nameof(EnableCaseWorkflow), true)]
        [Lookup("/api/CaseWorkflow/ByEntityAnalysisModelId", TextField = "name", ValueField = "guid",
            ParentField = nameof(EntityAnalysisModelId))]
        [Key(9)]
        public Guid CaseWorkflowGuid { get; set; }

        [Description("The Case Workflow Status, rolling up to Case Workflow, that the new Case will be assigned " +
                     "to. Required when EnableCaseWorkflow is true.")]
        [FormField(Group = "Case Workflow", Order = 30, Widget = "select")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [RequiredWhen(nameof(EnableCaseWorkflow), true)]
        [Lookup("/api/CaseWorkflowStatus/ByCaseWorkflowGuid", TextField = "name", ValueField = "guid",
            ParentField = nameof(CaseWorkflowGuid))]
        [Key(10)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Description("The Request XPath, Inline Script or Inline Function data element used as the Case Key " +
                     "(e.g. Account Id) when creating the Case. Required when EnableCaseWorkflow is true.")]
        [FormField(Group = "Case Workflow", Order = 40, Widget = "select", Token = true)]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [RequiredWhen(nameof(EnableCaseWorkflow), true)]
        [Lookup("/api/GetEntityAnalysisPotentialMultiPartStringNames", TextField = "value", ValueField = "value",
            ParentField = nameof(EntityAnalysisModelId))]
        [Key(11)]
        public string? CaseKey { get; set; }

        [Description("When true, a BPMN process is started as a consequence of this Activation Rule matching. " +
                     "The process runs without a Case and is identified by the match's Entity Analysis Model " +
                     "Instance Entry Guid. A rule in shadow mode never starts a process.")]
        [FormField(Group = "Process", Order = 10, Widget = "switch", Label = "Start a process")]
        [NewDefault(false)]
        [Key(50)]
        public bool EnableProcess { get; set; }

        [Description("The definition key of the BPMN process to start. Required when EnableProcess is true, " +
                     "up to 64 characters, and the process must have an approved version.")]
        [FormField(Group = "Process", Order = 20, Label = "Process", Widget = "select")]
        [VisibleWhen(nameof(EnableProcess), true)]
        [RequiredWhen(nameof(EnableProcess), true)]
        [Lookup("/api/EntityAnalysisModelActivationRule/Processes", TextField = "name", ValueField = "definitionKey")]
        [Key(51)]
        public string? ProcessDefinitionKey { get; set; }

        [Description("When true, the percentage of Case creations given by BypassSuspendSample are set to a " +
                     "Bypass Suspend status rather than progressing normally.")]
        [FormField(Group = "Case Workflow", Order = 50, Widget = "switch")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [NewDefault(false)]
        [Key(12)]
        public bool EnableBypass { get; set; }

        [Description("The percentage (0-1) of Case creations to set to a Bypass Suspend status.")]
        [FormField(Group = "Case Workflow", Order = 60, Widget = "slider")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [VisibleWhen(nameof(EnableBypass), true)]
        [NewDefault(0)]
        [Key(13)]
        public double BypassSuspendSample { get; set; }

        [Description("Unit of Bypass Suspend Value, for the purpose of setting the date a Bypass-Suspended Case " +
                     "moves to Closed: Minutes (n), Hours (h), Days (d), Months (m).")]
        [FormField(Group = "Case Workflow", Order = 70, Widget = "radio")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [VisibleWhen(nameof(EnableBypass), true)]
        [NewDefault('h')]
        [Options(typeof(IntervalUnit), IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day, IntervalUnit.Month)]
        [Key(14)]
        [MessagePackFormatter(typeof(CharAsStringFormatter))]
        public char BypassSuspendInterval { get; set; } = 'h';

        [Description("The interval value, taken together with BypassSuspendInterval, for the purpose of setting " +
                     "the date a Bypass-Suspended Case moves to Closed.")]
        [FormField(Group = "Case Workflow", Order = 80, Widget = "number")]
        [VisibleWhen(nameof(EnableCaseWorkflow), true)]
        [VisibleWhen(nameof(EnableBypass), true)]
        [NewDefault(0)]
        [Key(15)]
        public int BypassSuspendValue { get; set; }

        [Description("When true, the Response Elevation value is raised alongside other outbound communication " +
                     "messages on this Activation Rule matching.")]
        [FormField(Group = "Response Elevation", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(16)]
        public bool EnableResponseElevation { get; set; }

        [Description("The integer response elevation level reported in the response payload such that a " +
                     "consolidated response (e.g. a transaction decline or hold) can be inferred. It must fall " +
                     "inside an active Response Elevation Range of the Model, otherwise the elevation is not " +
                     "sent out. The range is picked by name and the exact level is then any whole number from " +
                     "its minimum, the default, to its maximum. Enforced when EnableResponseElevation is true.")]
        [FormField(Group = "Response Elevation", Order = 20, Widget = "select")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [Lookup("/api/EntityAnalysisModelResponseElevationRange/ByEntityAnalysisModelId", TextField = "label",
            ValueField = "minimum", UpperField = "maximum", ParentField = nameof(EntityAnalysisModelId))]
        [NewDefault(0)]
        [Key(17)]
        public int ResponseElevation { get; set; }

        [Description("Free text detailing the Activation Rule match -- for example, the message to be served to " +
                     "the customer in an online fraud prevention implementation.")]
        [FormField(Group = "Response Elevation", Order = 30, Widget = "textarea",
            Placeholder = "e.g. This transaction needs verification.")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [Key(18)]
        public string? ResponseElevationContent { get; set; }

        [Description("A URL to redirect the user or advertising exchange to on this Activation Rule matching.")]
        [FormField(Group = "Response Elevation", Order = 40, Placeholder = "https://example.com/verify")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [Key(19)]
        public string? ResponseElevationRedirect { get; set; }

        [Description("When true, this Activation Rule match ticks out a message to the Activation Watcher. Used " +
                     "in conjunction with a Model-level sample so as not to flood the Activation Watcher in " +
                     "high-throughput implementations.")]
        [FormField(Group = "Response Elevation", Order = 50, Widget = "switch")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [NewDefault(false)]
        [Key(20)]
        public bool SendToActivationWatcher { get; set; }

        [Description("The identifier value (e.g. Account Id) accompanying the message sent to the Activation " +
                     "Watcher. Required when EnableResponseElevation and SendToActivationWatcher are both true.")]
        [FormField(Group = "Response Elevation", Order = 60, Widget = "select", Token = true)]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [VisibleWhen(nameof(SendToActivationWatcher), true)]
        [RequiredWhen(nameof(EnableResponseElevation), true)]
        [RequiredWhen(nameof(SendToActivationWatcher), true)]
        [Lookup("/api/GetEntityAnalysisPotentialMultiPartStringNames", TextField = "value", ValueField = "value",
            ParentField = nameof(EntityAnalysisModelId))]
        [Key(21)]
        public string? ResponseElevationKey { get; set; }

        [Description("The fore colour (hex) sent to the Activation Watcher and response payload. Required when " +
                     "EnableResponseElevation and SendToActivationWatcher are both true.")]
        [FormField(Group = "Response Elevation", Order = 70, Widget = "colour")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [VisibleWhen(nameof(SendToActivationWatcher), true)]
        [RequiredWhen(nameof(EnableResponseElevation), true)]
        [RequiredWhen(nameof(SendToActivationWatcher), true)]
        [Key(22)]
        public string? ResponseElevationForeColor { get; set; }

        [Description("The back colour (hex) sent to the Activation Watcher and response payload. Required when " +
                     "EnableResponseElevation and SendToActivationWatcher are both true.")]
        [FormField(Group = "Response Elevation", Order = 80, Widget = "colour")]
        [VisibleWhen(nameof(EnableResponseElevation), true)]
        [VisibleWhen(nameof(SendToActivationWatcher), true)]
        [RequiredWhen(nameof(EnableResponseElevation), true)]
        [RequiredWhen(nameof(SendToActivationWatcher), true)]
        [Key(23)]
        public string? ResponseElevationBackColor { get; set; }

        [Description("When true, TTL Counter incrementation occurs on this Activation Rule matching.")]
        [FormField(Group = "TTL Counter", Order = 10, Widget = "switch", Label = "Increment TTL counter")]
        [NewDefault(false)]
        [Key(24)]
        public bool EnableTtlCounter { get; set; }

        [Description("The Model containing the TTL Counter to increment. Required when EnableTtlCounter is true.")]
        [FormField(Group = "TTL Counter", Order = 20, Widget = "select", Label = "Model")]
        [VisibleWhen(nameof(EnableTtlCounter), true)]
        [RequiredWhen(nameof(EnableTtlCounter), true)]
        [Lookup("/api/EntityAnalysisModel", TextField = "name", ValueField = "guid")]
        [Key(25)]
        public Guid EntityAnalysisModelGuidTtlCounter { get; set; }

        [Description("The TTL Counter, configured on the selected Model, to be incremented. Required when " +
                     "EnableTtlCounter is true.")]
        [FormField(Group = "TTL Counter", Order = 30, Widget = "select", Label = "TTL counter")]
        [VisibleWhen(nameof(EnableTtlCounter), true)]
        [RequiredWhen(nameof(EnableTtlCounter), true)]
        [Lookup("/api/EntityAnalysisModelTtlCounter/ByEntityAnalysisModelGuid", TextField = "name",
            ValueField = "guid", ParentField = nameof(EntityAnalysisModelGuidTtlCounter))]
        [Key(26)]
        public Guid EntityAnalysisModelTtlCounterGuid { get; set; }

        [Description("A percentage (0-1) of matching transactions or events that are persisted to the database. " +
                     "The sample is only taken when the rule returns True -- useful for high-volume Models where " +
                     "reviewing every match is impractical.")]
        [FormField(Group = "Output and Sampling", Order = 10, Widget = "slider")]
        [NewDefault(1)]
        [Key(27)]
        public double ActivationSample { get; set; }

        [Description("When true, an occurrence of this Activation Rule matching is displayed in the Case " +
                     "Management Case Key Journal. Typically left false for TTL Counter increments that should " +
                     "not clutter the journal.")]
        [FormField(Group = "Output and Sampling", Order = 20, Widget = "switch")]
        [NewDefault(true)]
        [Key(28)]
        public bool Visible { get; set; }

        [Description("When true, this Activation Rule runs in shadow mode: it is evaluated and every match is " +
                     "recorded in the archive and shown in the Case Key Journal as shadow, but a match has no " +
                     "effect. There is no Response Elevation, Case, hold, notification, webhook, TTL Counter " +
                     "increment, Activation Watcher entry, process started or chaining into later rules. Use it to observe a new or " +
                     "retuned rule against live traffic, then switch it off through approval to promote it.")]
        [FormField(Group = "Output and Sampling", Order = 25, Widget = "switch")]
        [NewDefault(false)]
        [Key(48)]
        public bool Shadow { get; set; }

        [Description("When true, this Activation Rule is subject and visible to a reprocessing job.")]
        [FormField(Group = "Output and Sampling", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(29)]
        public bool EnableReprocessing { get; set; }

        [Description("When true, every match of this Activation Rule is persisted to the Archive Key table for " +
                     "later analysis.")]
        [FormField(Group = "Output and Sampling", Order = 40, Widget = "switch", Label = "Archive Key")]
        [NewDefault(false)]
        [Key(30)]
        public bool ReportTable { get; set; }

        [Description("Whether the response payload is returned for a match on this Activation Rule.")]
        [FormField(Group = "Output and Sampling", Order = 50, Widget = "switch")]
        [NewDefault(false)]
        [Key(31)]
        public bool ResponsePayload { get; set; }

        [Description("Count of transactions or events evaluated against this Activation Rule. Server-maintained. " +
                     "Read-only; reset via the dedicated Reset operation.")]
        [FormField(Group = "Activity", Order = 10, ReadOnly = true)]
        [Key(32)]
        public long EvaluationCounter { get; set; }

        [Description("Count of matches (activations) of this Activation Rule. Server-maintained. Read-only; " +
                     "reset via the dedicated Reset operation.")]
        [FormField(Group = "Activity", Order = 20, ReadOnly = true)]
        [Key(33)]
        public long ActivationCounter { get; set; }

        [Description("Timestamp (UTC) of the most recent activation counted in ActivationCounter. Server-" +
                     "maintained. Read-only.")]
        [FormField(Group = "Activity", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(34)]
        public DateTimeOffset? ActivationCounterDate { get; set; }

        [Description("Globally-addressable identifier for this row, stable across environments and the form "
                     + "in which every other area refers to it. Server-assigned. Read-only.")]
        [Key(35)]
        public Guid Guid { get; set; }

        [Description("When true, this Activation Rule participates in evaluation on transaction invocation.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(36)]
        public bool Active { get; set; }

        [Description("When true, this Activation Rule is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(37)]
        public bool Locked { get; set; }

        [Description("The compiled Builder/Coder rule script tested against the Payload and other collection " +
                     "data objects available thus far in model invocation (TTL Counters, Abstraction, Adaptation, " +
                     "Abstraction Calculation, Sanctions, Dictionary, Activation); must return True on match, " +
                     "False otherwise. Required when RuleScriptTypeId is 1 (Builder); not required when " +
                     "RuleScriptTypeId is 2 (Coder).")]
        [FormField(Group = "Rule", Order = 20)]
        [RequiredWhen(nameof(RuleScriptTypeId), 1)]
        [Key(38)]
        public string BuilderRuleScript { get; set; } = string.Empty;

        [Description("The Query Builder JSON definition backing BuilderRuleScript. Required when RuleScriptTypeId " +
                     "is 1 (Builder); not required when RuleScriptTypeId is 2 (Coder).")]
        [FormField(Group = "Rule", Order = 30)]
        [RequiredWhen(nameof(RuleScriptTypeId), 1)]
        [Key(39)]
        public string Json { get; set; } = string.Empty;

        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(40)]
        public int Id { get; set; }

        [Description("User who created this Activation Rule. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(41)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this Activation Rule was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(42)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who last updated this Activation Rule. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(43)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this Activation Rule was last updated. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(44)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number, incremented on every update. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(45)]
        public int Version { get; set; }

        [Description("User who deleted this Activation Rule, if soft-deleted. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(46)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this Activation Rule was soft-deleted, if applicable. Server-assigned. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(47)]
        public DateTimeOffset? DeletedDate { get; set; }
    }
}