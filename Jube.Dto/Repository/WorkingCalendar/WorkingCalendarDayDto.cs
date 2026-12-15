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

namespace Jube.Dto.Repository.WorkingCalendar
{
    [MessagePackObject]
    public class WorkingCalendarDayDto
    {
        [Description("The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday.")]
        [Key(0)]
        public int DayOfWeek { get; set; }

        [Description("When the working period starts, as local time HH:mm in the calendar's time zone, such as 09:00.")]
        [Key(1)]
        public string Start { get; set; } = string.Empty;

        [Description(
            "When the working period ends, as local time HH:mm in the calendar's time zone, such as 17:00. 24:00 is the end of the day.")]
        [Key(2)]
        public string End { get; set; } = string.Empty;
    }
}