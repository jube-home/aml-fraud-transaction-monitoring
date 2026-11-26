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
    public class AskJoobyRunMonitorPathRevisionDto
    {
        [Description("1 for the first plan written.")]
        [Key(0)]
        public int Number { get; set; }

        [Description("When it was written, in UTC.")]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Description("False when the plan was refused, so it was never in force.")]
        [Key(2)]
        public bool Accepted { get; set; }

        [Description("The steps as written.")]
        [Key(3)]
        public List<AskJoobyRunMonitorPathStepDto> Steps { get; set; } = [];

        [Description("The reason the main agent gave when it changed the steps or the status, or null.")]
        [Key(4)]
        public string? Reason { get; set; }

        [Description("True when this revision replaced the steps rather than only moving their status.")]
        [Key(5)]
        public bool Replan { get; set; }
    }
}
