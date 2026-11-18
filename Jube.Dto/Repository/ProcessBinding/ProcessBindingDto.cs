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
using MessagePack;
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessBinding
{
    [MessagePackObject]
    public class ProcessBindingDto
    {
        [Description("Server-assigned identifier of the binding. Read-only.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action, 6 model.")]
        [Key(1)]
        public int EntityKind { get; set; }

        [Description("The guid of the form, macro, status, case workflow or action the process is attached to.")]
        [Key(2)]
        public Guid EntityGuid { get; set; }

        [Description("The name of that form, macro or status. Read-only.")]
        [Key(3)]
        public string EntityName { get; set; } = string.Empty;

        [Description("The BPMN process id to start. Its latest version must be approved.")]
        [Key(4)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("1 starts the process when the entity is used: a form submitted, a macro run, a case moved into the status. 2 a process decides the action; see Decision.")]
        [Key(5)]
        public int Mode { get; set; } = 1;

        [Description("Maps process variable names to event variable names. Empty hands the process every variable the event declares under the same name.")]
        [Key(6)]
        public Dictionary<string, string> VariableMapping { get; set; } = [];

        [Description("True lets the binding react to a use of the entity that was itself caused by a process step. Leave false to prevent loops.")]
        [Key(7)]
        public bool ReEntrant { get; set; }

        [Description("False switches the binding off without removing it.")]
        [Key(8)]
        public bool Enabled { get; set; } = true;

        [Description("0 starts a process when the entity is used. Otherwise a process decides the action: 1 closing a case of the workflow, 2 moving a case into the status, 3 reopening a case of the workflow, 4 releasing a held payment of the workflow, 5 refusing one, 6 submitting the form, 7 running the macro, 8 adding a note with the action, 9 approval of a model's changes. A workflow takes 1, 3, 4 or 5; a status 0 or 2; a form 0 or 6; a macro 0 or 7; an action 0 or 8; a model 9.")]
        [Key(9)]
        public int Decision { get; set; }

        [Description("For a binding that starts a process (Decision 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running.")]
        [Key(10)]
        public int CompletionPolicy { get; set; }

        [Description("For a binding that decides an action: the hours after which a request still waiting is expired. Null never expires by itself.")]
        [Key(11)]
        public int? ExpireAfterHours { get; set; }

        [Description("For a binding that decides an action: how many different people, other than the requester, must have completed a task of the process before its apply step acts, from 1 to 10. The diagram can ask for more and never fewer.")]
        [Key(12)]
        public int RequiredApprovers { get; set; } = 1;

        [Description("For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. Leave true for every other kind of binding.")]
        [Key(13)]
        public bool AllowOutside { get; set; } = true;

        [Description("The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(14)]
        public string? DefinitionName { get; set; }
    }
}
