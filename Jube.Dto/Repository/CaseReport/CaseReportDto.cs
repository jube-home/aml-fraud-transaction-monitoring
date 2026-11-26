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

using System;
using System.Collections.Generic;
using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseReport
{
    [Description("A regulatory report about a case, with its history.")]
    [MessagePackObject]
    public class CaseReportDto
    {
        [Description("The report identifier.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The case it is about.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Description("The profile used.")]
        [Key(2)]
        public string ProfileName { get; set; } = string.Empty;

        [Description("The profile version.")]
        [Key(3)]
        public int ProfileVersion { get; set; }

        [Description("The FIU report type.")]
        [Key(4)]
        public string ReportCode { get; set; } = string.Empty;

        [Description("1 Draft, 2 Validated, 3 Pending approval, 4 Approved, 5 Submitted, 6 Acknowledged, 7 Rejected by the FIU, 8 Withdrawn.")]
        [Key(5)]
        public int StateId { get; set; }

        [Description("The version in force.")]
        [Key(6)]
        public int CurrentVersion { get; set; }

        [Description("The FIU reference, once submitted.")]
        [Key(7)]
        public string? FiuReference { get; set; }

        [Description("Who started it.")]
        [Key(8)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When it was started.")]
        [Key(9)]
        public DateTimeOffset CreatedDate { get; set; }

        [Description("Who recorded it as submitted.")]
        [Key(10)]
        public string? SubmittedUser { get; set; }

        [Description("When.")]
        [Key(11)]
        public DateTimeOffset? SubmittedDate { get; set; }

        [Description("The analyst entered fields of the current version, a JSON object.")]
        [Key(12)]
        public string FieldsJson { get; set; } = "{}";

        [Description("The versions, newest first.")]
        [Key(13)]
        public List<CaseReportVersionDto> Versions { get; set; } = [];

        [Description("The approval decisions, newest first.")]
        [Key(14)]
        public List<CaseReportApprovalDto> Approvals { get; set; } = [];

        [Description("The FIU feedback, newest first.")]
        [Key(15)]
        public List<CaseReportFeedbackDto> Feedback { get; set; } = [];

        [Description("The issues of the last validation of the current version.")]
        [Key(16)]
        public List<CaseReportIssueDto> Issues { get; set; } = [];
    }
}
