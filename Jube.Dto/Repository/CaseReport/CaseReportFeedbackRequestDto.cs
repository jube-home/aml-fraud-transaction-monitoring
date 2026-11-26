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
    [Description("Recording what the FIU said about a submitted report.")]
    [MessagePackObject]
    public class CaseReportFeedbackRequestDto
    {
        [Description("The report. Required.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("1 Acknowledged, 2 Rejected, 3 Information requested. Required.")]
        [Key(1)]
        public int KindId { get; set; }

        [Description("The FIU message, at most 2000 characters.")]
        [Key(2)]
        public string? Message { get; set; }

        [Description("The field the FIU pointed at, at most 500 characters.")]
        [Key(3)]
        public string? FieldPath { get; set; }

        [Description("When the FIU responded, in UTC; now when empty.")]
        [Key(4)]
        public DateTime? ReceivedDate { get; set; }
    }
}
