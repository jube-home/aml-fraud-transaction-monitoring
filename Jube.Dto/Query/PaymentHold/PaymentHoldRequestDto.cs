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

namespace Jube.Dto.Query.PaymentHold
{
    [MessagePackObject]
    public class PaymentHoldRequestDto
    {
        [Description("Identifier of the request.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("Version approvals are recorded against.")]
        [Key(1)]
        public int Version { get; set; }

        [Description("What is asked for: 1 Release, 2 Refuse.")]
        [Key(2)]
        public int ActionId { get; set; }

        [Description("The reason the maker gave.")]
        [Key(3)]
        public string? Reason { get; set; }

        [Description("Who made or last resubmitted the request.")]
        [Key(4)]
        public string? Maker { get; set; }

        [Description("When it was made or last resubmitted.")]
        [Key(5)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("1 Awaiting approval, 2 Rejected, 3 Approved not applied, 4 Applied, 5 Overtaken.")]
        [Key(6)]
        public int StatusId { get; set; }

        [Description("The users who have approved this version.")]
        [Key(7)]
        public List<string> Approvers { get; set; } = [];

        [Description("How many distinct approvers are needed.")]
        [Key(8)]
        public int ApprovalsRequired { get; set; }

        [Description("The note recorded with the latest approval or rejection of this version.")]
        [Key(9)]
        public string? Note { get; set; }

        [Description("True when the caller may approve or reject.")]
        [Key(10)]
        public bool CanApprove { get; set; }

        [Description("True when the caller may apply an approved request again.")]
        [Key(11)]
        public bool CanApply { get; set; }

        [Description("True when the caller may retract the request.")]
        [Key(12)]
        public bool CanRetract { get; set; }

        [Description("True when the caller may resubmit a rejected request.")]
        [Key(13)]
        public bool CanResubmit { get; set; }
    }
}
