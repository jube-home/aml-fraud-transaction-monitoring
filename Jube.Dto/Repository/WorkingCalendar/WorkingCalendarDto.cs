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
    public class WorkingCalendarDto
    {
        [Description(
            "The IANA time zone name, such as Europe/London, in which the working times and holidays are read.")]
        [Key(0)]
        public string TimeZoneId { get; set; } = "UTC";

        [Description(
            "The working periods. A weekday with none is not a working day. A weekday may have several, such as a morning and an afternoon.")]
        [Key(1)]
        public List<WorkingCalendarDayDto>? Days { get; set; } = [];

        [Description("Whole days on which nobody works, whatever the weekday.")]
        [Key(2)]
        public List<WorkingCalendarHolidayDto>? Holidays { get; set; } = [];

        [Description(
            "True while the tenant has never saved a calendar and the built in Monday to Friday 09:00 to 17:00 UTC calendar applies. Read-only.")]
        [Key(3)]
        public bool IsDefault { get; set; }
    }
}