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
    public class AskJoobyRunMonitorEventDto
    {
        [Description("The event's id, which orders events.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("What happened: UserStop, UserSteer or WrapUp.")]
        [Key(1)]
        public string Kind { get; set; } = string.Empty;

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
