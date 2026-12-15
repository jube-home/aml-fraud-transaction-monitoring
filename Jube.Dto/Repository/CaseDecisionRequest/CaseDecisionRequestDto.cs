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

namespace Jube.Dto.Repository.CaseDecisionRequest
{
    [MessagePackObject]
    public class CaseDecisionRequestDto
    {
        [Description("The request id. Read-only.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The case the decision is about. Read-only.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Description(
            "1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro. Read-only.")]
        [Key(2)]
        public int Kind { get; set; }

        [Description("1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn. Read-only.")]
        [Key(3)]
        public int State { get; set; }

        [Description("What the decision would apply, as JSON. Read-only.")]
        [Key(4)]
        public string PayloadJson { get; set; } = string.Empty;

        [Description("Who asked for the decision. Read-only.")]
        [Key(5)]
        public string Requester { get; set; } = string.Empty;

        [Description("The Jube id of the process instance driving it, when one is. Read-only.")]
        [Key(6)]
        public long? ProcessInstanceId { get; set; }

        [Description("Who or what decided it, once it is no longer pending. Read-only.")]
        [Key(7)]
        public string? DecidedUser { get; set; }

        [Description("When it stopped being pending. Read-only.")]
        [Key(8)]
        public DateTime? DecidedDate { get; set; }

        [Description("The reason given when it was rejected, withdrawn or expired. Read-only.")]
        [Key(9)]
        public string? DecisionReason { get; set; }

        [Description("Why it failed, as a short code. Read-only.")]
        [Key(10)]
        public string? ErrorCode { get; set; }

        [Description("When it was asked for. Read-only.")]
        [Key(11)]
        public DateTime CreatedDate { get; set; }

        [Description("When it will be expired if still waiting, or null when it does not expire by itself. Read-only.")]
        [Key(12)]
        public DateTime? ExpiresDate { get; set; }
    }
}