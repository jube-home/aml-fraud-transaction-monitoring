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
using Jube.Dto.Repository.ProcessInstance;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseDecisionRequest
{
    [MessagePackObject]
    public class CaseDecisionRequestDetailDto
    {
        [Description("The decision request. Read-only.")]
        [Key(0)]
        public CaseDecisionRequestDto Request { get; set; } = new();

        [Description("The key of the process deciding the request, or null when none was started. Read-only.")]
        [Key(1)]
        public string? DefinitionKey { get; set; }

        [Description("The version of that process. Read-only.")]
        [Key(2)]
        public int VersionNumber { get; set; }

        [Description("The BPMN diagram of the process, or null when none was started. Read-only.")]
        [Key(3)]
        public string? DiagramXml { get; set; }

        [Description(
            "The steps the process instance has been through, from the engine. Empty when the engine cannot be reached. Read-only.")]
        [Key(4)]
        public List<ProcessInstanceActivityDto> Activities { get; set; } = [];

        [Description("False when the engine could not be asked, so the diagram shows no progress. Read-only.")]
        [Key(5)]
        public bool EngineReachable { get; set; }

        [Description("The people who completed tasks of the process, in order. Read-only.")]
        [Key(6)]
        public List<CaseDecisionRequestReviewerDto> Reviewers { get; set; } = [];

        [Description(
            "The display name of the process, from the catalogue, or null when the key is not in the catalogue. Read-only.")]
        [Key(7)]
        public string? DefinitionName { get; set; }

        [Description(
            "The step of the process the request is waiting at, or null when it is not waiting at one. Read-only.")]
        [Key(8)]
        public string? StepName { get; set; }

        [Description(
            "Who the step waits for: 1 a role, 2 a person, 3 a timer, 4 a message, 5 nothing, or null when unknown. Read-only.")]
        [Key(9)]
        public int? WaitingOnKind { get; set; }

        [Description("The name of the role or person the step waits for. Read-only.")]
        [Key(10)]
        public string? WaitingOnName { get; set; }

        [Description("Since when the process has waited at that step. Read-only.")]
        [Key(11)]
        public DateTime? WaitingSince { get; set; }

        [Description(
            "True when the people who can approve could be worked out, which needs a pending request waiting for a role or a person. Read-only.")]
        [Key(12)]
        public bool ApproversKnown { get; set; }

        [Description("How many people other than the requester can approve it. Read-only.")]
        [Key(13)]
        public int ApproverCount { get; set; }

        [Description("The first ten of those people, by name. Read-only.")]
        [Key(14)]
        public List<string> Approvers { get; set; } = [];

        [Description(
            "True when nobody but the requester could approve it, so it cannot be approved until it is withdrawn or another person is given the role. Read-only.")]
        [Key(15)]
        public bool RequesterIsOnlyApprover { get; set; }

        [Description("True when the person asking is one of those who can approve it. Read-only.")]
        [Key(16)]
        public bool ViewerCanApprove { get; set; }
    }
}