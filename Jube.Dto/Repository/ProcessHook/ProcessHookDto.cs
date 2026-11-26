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

namespace Jube.Dto.Repository.ProcessHook
{
    [FormEndpoint("ProcessHook")]
    [FormKeys(Id = nameof(Id), Parent = nameof(ScopeId), ParentArea = "CaseWorkflow", NaturalKey = nameof(Name))]
    [LockField(nameof(ManagedByBinding))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Trigger", Order = 20)]
    [FormGroup("Process", Order = 30)]
    [FormGroup("Limits", Order = 40, Collapsed = true)]
    [MessagePackObject]
    public class ProcessHookDto
    {
        [Description("Server-assigned identifier of the hook. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("A name to recognise the hook by, up to 100 characters.")]
        [FormField(Group = "Identity", Order = 10)]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("Optional free-text description of what this Process Hook is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(16)]
        public string? Description { get; set; }

        [Description("The platform event the hook listens to: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue.")]
        [FormField(Group = "Trigger", Order = 10, Label = "Event", Widget = "select")]
        [Options(typeof(ProcessHookEventKind))]
        [NewDefault(1)]
        [ListColumn(Order = 20, Title = "Event")]
        [Key(2)]
        public int EventKind { get; set; }

        [Description("Narrows the hook to one scope of the event, such as a case workflow id, or a model id for the Activation rule matched event. Empty matches all.")]
        [FormField(Group = "Trigger", Order = 20, Label = "Only for this workflow id (empty for all)")]
        [ListColumn(Order = 25, Title = "Workflow")]
        [Key(3)]
        public int? ScopeId { get; set; }

        [Description("1 starts a new process instance, 2 correlates a message into the waiting instance for the " +
                     "event's business key.")]
        [FormField(Group = "Process", Order = 10, Label = "Does", Widget = "radio")]
        [Options(typeof(ProcessHookModeChoice))]
        [NewDefault(1)]
        [ListColumn(Order = 30, Title = "Does")]
        [Key(4)]
        public int Mode { get; set; } = 1;

        [Description("The BPMN process id to start. Its latest version must be approved. For mode 2 it names the " +
                     "process expected to be waiting.")]
        [FormField(Group = "Process", Order = 20, Label = "Process")]
        [ListColumn(Order = 40, Title = "Process")]
        [Key(5)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The message to correlate, for mode 2 only.")]
        [FormField(Group = "Process", Order = 30, Label = "Message to correlate")]
        [VisibleWhen(nameof(Mode), 2)]
        [RequiredWhen(nameof(Mode), 2)]
        [Key(6)]
        public string? MessageName { get; set; }

        [Description("Maps process variable names to event variable names. Only variables the event is declared " +
                     "to expose can be named. Empty hands over every exposed variable under its own name.")]
        [FormField(Group = "Process", Order = 40, Label = "Variables passed to the process", Span = 2)]
        [Key(7)]
        public Dictionary<string, string> VariableMapping { get; set; } = [];

        [Description("True lets the hook react to events caused by a process step. Leave false to prevent loops.")]
        [FormField(Group = "Limits", Order = 10, Label = "React to events caused by a process step (can loop)", Widget = "switch")]
        [NewDefault(false)]
        [Key(8)]
        public bool ReEntrant { get; set; }

        [Description("False pauses the hook; events that arrive meanwhile are not queued for it.")]
        [FormField(Group = "Identity", Order = 20, Widget = "switch")]
        [NewDefault(true)]
        [ListColumn(Order = 50, Title = "Enabled")]
        [Key(9)]
        public bool Enabled { get; set; } = true;

        [Description("True starts one instance per business key however often the event arrives.")]
        [FormField(Group = "Limits", Order = 20, Label = "One instance per business key", Widget = "switch")]
        [NewDefault(true)]
        [Key(10)]
        public bool DedupePerBusinessKey { get; set; } = true;

        [Description("The most instances the hook may start in a minute, from 1 to 10000.")]
        [FormField(Group = "Limits", Order = 30, Label = "Starts per minute")]
        [NewDefault(60)]
        [Key(11)]
        public int MaxStartsPerMinute { get; set; } = 60;

        [Description("The most instances of the process that may run at once, from 1 to 100000.")]
        [FormField(Group = "Limits", Order = 40, Label = "Instances at once")]
        [NewDefault(100)]
        [Key(12)]
        public int MaxConcurrentInstances { get; set; } = 100;

        [Description("True when the hook is managed by a process binding on a form, macro or status; change the binding, " +
                     "not the hook. Read-only.")]
        [FormField(Group = "Identity", Order = 30, Label = "Managed by a binding", Widget = "switch", ReadOnly = true)]
        [NewDefault(false)]
        [ListColumn(Order = 60, Title = "Managed by a binding")]
        [Key(13)]
        public bool ManagedByBinding { get; set; }

        [Description("What the case may not do while an instance this hook started for it is running: 0 nothing, 1 it may not be closed. A hook managed by a status binding may carry 2 (it may not leave the status).")]
        [FormField(Group = "Limits", Order = 5, Label = "While the process runs", Widget = "select")]
        [Options(typeof(ProcessHookCompletionPolicy), ProcessHookCompletionPolicy.None, ProcessHookCompletionPolicy.NoClose)]
        [VisibleWhen(nameof(Mode), 1)]
        [NewDefault(0)]
        [Key(14)]
        public int CompletionPolicy { get; set; }

        [Description("The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(15)]
        public string? DefinitionName { get; set; }
    }
}
