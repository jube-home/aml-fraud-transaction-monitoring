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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBinding
{
    [FormEndpoint("ProcessBinding")]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityGuid),
        ParentAreas =
        [
            "CaseWorkflow", "CaseWorkflowStatus", "CaseWorkflowForm", "CaseWorkflowMacro", "CaseWorkflowAction",
            "EntityAnalysisModelReleaseHook"
        ],
        NaturalKey = nameof(DefinitionKey))]
    [FormGroup("Process", Order = 10)]
    [FormGroup("Decision", Order = 20)]
    [FormGroup("Start", Order = 30)]
    [FormGroup("Variables", Order = 40)]
    [MessagePackObject]
    public class ProcessBindingDto
    {
        [Description("Server-assigned identifier of the binding. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description(
            "1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action, 6 model, 7 release hook.")]
        [Key(1)]
        public int EntityKind { get; set; }

        [Description(
            "The guid of the form, macro, status, case workflow, action or release hook the process is attached to.")]
        [Key(2)]
        public Guid EntityGuid { get; set; }

        [Description("The name of that form, macro or status. Read-only.")]
        [Key(3)]
        public string EntityName { get; set; } = string.Empty;

        [Description("The BPMN process id to start. Its latest version must be approved.")]
        [FormField(Group = "Process", Order = 20, Label = "Process", Widget = "select")]
        [Lookup("/api/ProcessBinding/ProcessesByEntityGuid", TextField = "name", ValueField = "definitionKey",
            ParentField = nameof(EntityGuid))]
        [ListColumn(Order = 20, Title = "Process")]
        [Key(4)]
        public string? DefinitionKey { get; set; } = string.Empty;

        [Description(
            "1 starts the process when the entity is used: a form submitted, a macro run, a case moved into the status. 2 a process decides the action; see DecisionKindId.")]
        [Key(5)]
        public int Mode { get; set; } = 1;

        [Description(
            "Maps process variable names to event variable names. Empty hands the process every variable the event declares under the same name.")]
        [FormField(Group = "Variables", Order = 10, Label = "Variables passed to the process", Span = 2)]
        [VisibleWhen(nameof(DecisionKindId), 0)]
        [Key(6)]
        public Dictionary<string, string> VariableMapping { get; set; } = [];

        [Description(
            "True lets the binding react to a use of the entity that was itself caused by a process step. Leave false to prevent loops.")]
        [FormField(Group = "Start", Order = 20, Label = "React to events caused by a process step (can loop)",
            Widget = "switch")]
        [VisibleWhen(nameof(DecisionKindId), 0)]
        [NewDefault(false)]
        [Key(7)]
        public bool ReEntrant { get; set; }

        [Description("False switches the binding off without removing it.")]
        [FormField(Group = "Process", Order = 30, Widget = "switch")]
        [NewDefault(true)]
        [ListColumn(Order = 30, Title = "Enabled")]
        [Key(8)]
        public bool Enabled { get; set; } = true;

        [Description(
            "0 starts a process when the entity is used. Otherwise a process decides the action: 1 closing a case of the workflow, 2 moving a case into the status, 3 reopening a case of the workflow, 4 releasing a held payment of the workflow, 5 refusing one, 6 submitting the form, 7 running the macro, 8 adding a note with the action, 9 approval of a model's changes. A workflow takes 1, 3, 4 or 5; a status 0 or 2; a form 0 or 6; a macro 0 or 7; an action 0 or 8; a model 9; a release hook 4 or 5. A release hook binding is used ahead of the case workflow binding for the payments the hook handles, and when both are enabled the higher number of people applies.")]
        [FormField(Group = "Process", Order = 10, Label = "What the process does", Widget = "select")]
        [Lookup("/api/ProcessBinding/DecisionsByEntityGuid", TextField = "name", ValueField = "id",
            ParentField = nameof(EntityGuid))]
        [Options(typeof(ProcessBindingDecisionKind))]
        [ListColumn(Order = 10, Title = "What the process does")]
        [Key(9)]
        public int DecisionKindId { get; set; }

        [Description(
            "For a binding that starts a process (DecisionKindId 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running.")]
        [FormField(Group = "Start", Order = 10, Label = "While the process runs", Widget = "select")]
        [Options(typeof(ProcessHookCompletionPolicy))]
        [VisibleWhen(nameof(DecisionKindId), 0)]
        [NewDefault(0)]
        [Key(10)]
        public int CompletionPolicyId { get; set; }

        [Description(
            "Unit of the value that follows: h hours, d days. Send ExpireAfterInterval with ExpireAfterValue. For a binding that decides an action: how long a request may wait before it is expired, up to 365 days. Leave the value empty so that it never expires by itself.")]
        [FormField(Group = "Decision", Order = 10, Label = "Expire a waiting request after", Widget = "radio")]
        [Options(typeof(IntervalUnit), IntervalUnit.Hour, IntervalUnit.Day)]
        [NewDefault("h")]
        [VisibleWhen(nameof(DecisionKindId), 1, 2, 3, 4, 5, 6, 7, 8, Op = ConditionOp.In)]
        [Key(15)]
        public string? ExpireAfterInterval { get; set; }

        [Description(
            "How many ExpireAfterInterval units. For a binding that decides an action: how long a request may wait before it is expired, up to 365 days. Leave the value empty so that it never expires by itself.")]
        [FormField(Group = "Decision", Order = 11, Label = "Expiry value", Widget = "number",
            Placeholder = "empty never")]
        [VisibleWhen(nameof(DecisionKindId), 1, 2, 3, 4, 5, 6, 7, 8, Op = ConditionOp.In)]
        [Key(16)]
        public int? ExpireAfterValue { get; set; }

        [Description(
            "Calculated by the server from ExpireAfterInterval and ExpireAfterValue. Read-only: a value sent on update is ignored. " +
            "On insert only, when ExpireAfterValue is empty, a value here is converted to the pair.")]
        [Key(11)]
        public int? ExpireAfterHours { get; set; }

        [Description(
            "For a binding that decides an action: how many different people, other than the requester, must have completed a task of the process before its apply step acts, from 1 to 10. The diagram can ask for more and never fewer.")]
        [FormField(Group = "Decision", Order = 20, Label = "People who must complete a task")]
        [VisibleWhen(nameof(DecisionKindId), 0, Op = ConditionOp.NotEquals)]
        [NewDefault(1)]
        [Key(12)]
        public int RequiredApprovers { get; set; } = 1;

        [Description(
            "For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. Leave true for every other kind of binding.")]
        [FormField(Group = "Decision", Order = 30, Label = "Approve and Reject still work beside the process",
            Widget = "switch")]
        [VisibleWhen(nameof(DecisionKindId), 9)]
        [NewDefault(true)]
        [Key(13)]
        public bool AllowOutside { get; set; } = true;

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(14)]
        public string? DefinitionName { get; set; }
    }
}