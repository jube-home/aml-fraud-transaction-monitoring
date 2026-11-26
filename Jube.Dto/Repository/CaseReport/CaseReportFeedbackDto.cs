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
using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.CaseReport
{
    [Description("What the FIU said about a submitted report.")]
    [MessagePackObject]
    public class CaseReportFeedbackDto
    {
        [Description("The version it was about.")]
        [Key(0)]
        public int ReportVersion { get; set; }

        [Description("1 Acknowledged, 2 Rejected, 3 Information requested.")]
        [Key(1)]
        public int KindId { get; set; }

        [Description("The FIU message.")]
        [Key(2)]
        public string? Message { get; set; }

        [Description("The field the FIU pointed at.")]
        [Key(3)]
        public string? FieldPath { get; set; }

        [Description("When the FIU responded.")]
        [Key(4)]
        public DateTimeOffset ReceivedDate { get; set; }

        [Description("Who recorded it.")]
        [Key(5)]
        public string RecordedUser { get; set; } = string.Empty;
    }
}
