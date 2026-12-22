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

namespace Jube.Dto.Repository.ProcessTask
{
    [MessagePackObject]
    public class ProcessTaskDto
    {
        [Description("The engine task id. Read-only.")]
        [Key(0)]
        public string TaskId { get; set; } = string.Empty;

        [Description("What the task asks of the person. Read-only.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("When the task was created. Read-only.")]
        [Key(2)]
        public DateTimeOffset? Created { get; set; }

        [Description("The Jube id of the process instance the task belongs to. Read-only.")]
        [Key(3)]
        public long InstanceId { get; set; }

        [Description("The process the task belongs to. Read-only.")]
        [Key(4)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("What the instance is about, usually a case id. Read-only.")]
        [Key(5)]
        public string BusinessKey { get; set; } = string.Empty;

        [Description("The case the task is about, when it carries a case form. Read-only.")]
        [Key(6)]
        public int? CaseId { get; set; }

        [Description("The case key of that case. Read-only.")]
        [Key(7)]
        public string? CaseKey { get; set; }

        [Description("The case key value of that case. Read-only.")]
        [Key(8)]
        public string? CaseKeyValue { get; set; }

        [Description("The case form to complete the task with, when it has one. Read-only.")]
        [Key(9)]
        public int? CaseWorkflowFormId { get; set; }

        [Description("The name of that case form. Read-only.")]
        [Key(10)]
        public string? FormName { get; set; }

        [Description(
            "The person who has claimed the task, empty when it is waiting for anyone in the role. Read-only.")]
        [Key(11)]
        public string? Assignee { get; set; }

        [Description("True when the calling user is the one who claimed the task. Read-only.")]
        [Key(12)]
        public bool ClaimedByMe { get; set; }

        [Description(
            "The decision request this task belongs to, when the process is deciding an action on a case: the person is asked to approve or reject it. Read-only.")]
        [Key(13)]
        public long? DecisionRequestId { get; set; }

        [Description(
            "What the decision request is about: 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold refusal, 6 form, 7 macro. Read-only.")]
        [Key(14)]
        public int? DecisionKind { get; set; }

        [Description(
            "When the task is due, from the due duration the diagram declares on the step, or null when it declares none. Read-only.")]
        [Key(15)]
        public DateTimeOffset? DueDate { get; set; }

        [Description("True when the task is past its due date and still open. Read-only.")]
        [Key(16)]
        public bool Overdue { get; set; }

        [Description(
            "True when the person decides the task by approving or rejecting it, as for a decision request or the approval of a change. Read-only.")]
        [Key(17)]
        public bool OffersOutcome { get; set; }

        [Description("What the task is about when it is not a case, for example the change being approved. Read-only.")]
        [Key(18)]
        public string? Subject { get; set; }

        [Description(
            "What the person must do, the plain text of the documentation the diagram gives the step, up to 600 characters, or null when it gives none. Read-only.")]
        [Key(19)]
        public string? Description { get; set; }

        [Description(
            "The outcomes the diagram offers the person to choose from, empty when it declares none. When there are some, one must be chosen to complete the task. Read-only.")]
        [Key(20)]
        public List<ProcessTaskOutcomeDto> Outcomes { get; set; } = [];

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(21)]
        public string? DefinitionName { get; set; }
    }
}