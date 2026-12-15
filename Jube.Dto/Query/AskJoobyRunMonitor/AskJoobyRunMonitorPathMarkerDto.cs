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

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorPathMarkerDto
    {
        [Description("The position of the first item that left the plan.")]
        [Key(0)]
        public int Sequence { get; set; }

        [Description(
            "UnplannedSpecialist when the plan did not name the specialist, DuplicateDelegation when it repeated an earlier task.")]
        [Key(1)]
        public string Reason { get; set; } = string.Empty;

        [Description("The agent that was sent out.")]
        [Key(2)]
        public string? Subject { get; set; }

        [Description("How the run ended: the stop reason, or Running.")]
        [Key(3)]
        public string? Outcome { get; set; }
    }
}