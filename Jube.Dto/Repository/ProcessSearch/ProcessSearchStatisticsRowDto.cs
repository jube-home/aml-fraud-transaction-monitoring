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

namespace Jube.Dto.Repository.ProcessSearch
{
    [MessagePackObject]
    public class ProcessSearchStatisticsRowDto
    {
        [Description("The process key. Read-only.")]
        [Key(0)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The process name. Read-only.")]
        [Key(1)]
        public string DefinitionName { get; set; } = string.Empty;

        [Description("The step element id; null on the row that totals the whole process. Read-only.")]
        [Key(2)]
        public string? StepKey { get; set; }

        [Description("The step name; null on the process total. Read-only.")]
        [Key(3)]
        public string? StepName { get; set; }

        [Description("Instances running at the step, or in the process. Read-only.")]
        [Key(4)]
        public int Running { get; set; }

        [Description("Instances that ended in the last 24 hours; only on the process total. Read-only.")]
        [Key(5)]
        public int CompletedLast24Hours { get; set; }

        [Description("Running instances with an overdue task. Read-only.")]
        [Key(6)]
        public int Overdue { get; set; }

        [Description("Running instances with an unresolved failed step. Read-only.")]
        [Key(7)]
        public int Incidents { get; set; }

        [Description(
            "Average minutes a finished run of the step took, from the step ledger; null when not known. Read-only.")]
        [Key(8)]
        public double? AverageMinutesInStep { get; set; }
    }
}