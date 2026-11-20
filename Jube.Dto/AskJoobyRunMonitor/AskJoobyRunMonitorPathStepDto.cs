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

namespace Jube.Dto.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorPathStepDto
    {
        [Description("The position of the step.")]
        [Key(0)]
        public int Number { get; set; }

        [Description("What the step does.")]
        [Key(1)]
        public string Step { get; set; } = string.Empty;

        [Description("The specialist the step names, or null when the main agent answers it itself.")]
        [Key(2)]
        public string? Specialist { get; set; }

        [Description("The stable the step names.")]
        [Key(3)]
        public string? Stable { get; set; }

        [Description("How the plan said the step would be known to have worked.")]
        [Key(4)]
        public string? Check { get; set; }

        [Description("The status the main agent recorded for the step when the plan carries one: Pending, InProgress, Done, " +
                     "Blocked or Skipped. Otherwise Delegated when a specialist was sent out for it, NoEvidence " +
                     "when none was.")]
        [Key(5)]
        public string Status { get; set; } = string.Empty;

        [Description("How many specialists were sent out for it.")]
        [Key(6)]
        public int Delegations { get; set; }
    }
}
