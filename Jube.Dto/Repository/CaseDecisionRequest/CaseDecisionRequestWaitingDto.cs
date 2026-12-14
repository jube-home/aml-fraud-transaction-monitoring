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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseDecisionRequest
{
    [MessagePackObject]
    public class CaseDecisionRequestWaitingDto
    {
        [Description("The request id. Read-only.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The case the decision is about. Read-only.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Description("The case key value of that case. Read-only.")]
        [Key(2)]
        public string? CaseKeyValue { get; set; }

        [Description(
            "1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note. Read-only.")]
        [Key(3)]
        public int Kind { get; set; }

        [Description("Who asked for the decision. Read-only.")]
        [Key(4)]
        public string Requester { get; set; } = string.Empty;

        [Description("When it was asked for. Read-only.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Description("When it will be expired if still waiting, or null when it does not expire by itself. Read-only.")]
        [Key(6)]
        public DateTime? ExpiresDate { get; set; }

        [Description("The key of the process deciding the request, or null when none was started. Read-only.")]
        [Key(7)]
        public string? DefinitionKey { get; set; }

        [Description("The display name of that process, or null when it is not in the catalogue. Read-only.")]
        [Key(8)]
        public string? DefinitionName { get; set; }

        [Description("The step it is waiting at. Read-only.")]
        [Key(9)]
        public string? StepName { get; set; }

        [Description(
            "Who the step waits for: 1 a role, 2 a person, 3 a timer, 4 a message, 5 nothing, or null when unknown. Read-only.")]
        [Key(10)]
        public int? WaitingOnKind { get; set; }

        [Description("The name of the role or person the step waits for. Read-only.")]
        [Key(11)]
        public string? WaitingOnName { get; set; }

        [Description("Since when the process has waited at that step. Read-only.")]
        [Key(12)]
        public DateTime? WaitingSince { get; set; }

        [Description("True when the people who can approve could be worked out. Read-only.")]
        [Key(13)]
        public bool ApproversKnown { get; set; }

        [Description("How many people other than the requester can approve it. Read-only.")]
        [Key(14)]
        public int ApproverCount { get; set; }

        [Description("True when nobody but the requester could approve it. Read-only.")]
        [Key(15)]
        public bool RequesterIsOnlyApprover { get; set; }

        [Description("True when the process instance has an incident. Read-only.")]
        [Key(16)]
        public bool HasIncident { get; set; }
    }
}