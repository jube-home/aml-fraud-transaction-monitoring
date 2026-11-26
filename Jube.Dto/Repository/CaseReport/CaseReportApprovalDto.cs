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
    [Description("The second person decision on a version.")]
    [MessagePackObject]
    public class CaseReportApprovalDto
    {
        [Description("The version decided.")]
        [Key(0)]
        public int ReportVersion { get; set; }

        [Description("1 Approved, 2 Rejected.")]
        [Key(1)]
        public int DecisionId { get; set; }

        [Description("The reason given.")]
        [Key(2)]
        public string? Note { get; set; }

        [Description("Who decided.")]
        [Key(3)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When.")]
        [Key(4)]
        public DateTimeOffset CreatedDate { get; set; }
    }
}
