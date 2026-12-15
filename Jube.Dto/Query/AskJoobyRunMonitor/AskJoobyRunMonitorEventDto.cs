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
    public class AskJoobyRunMonitorEventDto
    {
        [Description("The event's id, which orders events.")]
        [Key(0)]
        public int Id { get; set; }

        [Description(
            "What happened as an integer: 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer, 5 DriftDetected, 6 DriftSteer, 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume, 13 UserFlag, 14 CompactionFailed, 15 Compacted, 16 OnTaskVerdict.")]
        [Key(1)]
        public int KindId { get; set; }

        [Description("A small JSON description of the event. It never holds the text of a steer.")]
        [Key(2)]
        public string? Detail { get; set; }

        [Description("The user the event is attributed to.")]
        [Key(3)]
        public string? CreatedUser { get; set; }

        [Description("When it happened, in UTC.")]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }
    }
}