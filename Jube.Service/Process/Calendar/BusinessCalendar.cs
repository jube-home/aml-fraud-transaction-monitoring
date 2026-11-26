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

using Jube.Service.Process.Calendar.Models;

namespace Jube.Service.Process.Calendar
{
    public sealed class BusinessCalendar
    {
        public const int MaximumSearchDays = 3660;
        public const string DefaultTimeZoneId = "UTC";

        private readonly Dictionary<DayOfWeek, List<WorkingInterval>> byDay;
        private readonly HashSet<DateOnly> holidays;

        public BusinessCalendar(
            TimeZoneInfo zone, IEnumerable<WorkingInterval> intervals, IEnumerable<DateOnly>? holidays = null)
        {
            Zone = zone;

            byDay = intervals.GroupBy(i => i.Day)
                .ToDictionary(g => g.Key, g => g.OrderBy(i => i.StartMinute).ToList());

            this.holidays = [.. holidays ?? []];
        }

        public static BusinessCalendar Default { get; } = new(TimeZoneInfo.Utc,
            Enumerable.Range(1, 5).Select(d => new WorkingInterval((DayOfWeek)d, 9 * 60, 17 * 60)));

        public TimeZoneInfo Zone { get; }

        public IEnumerable<WorkingInterval> Intervals => byDay.Values.SelectMany(v => v);

        public bool HasWorkingTime => byDay.Count > 0;

        public DateTime AddWorkingTime(DateTime utcStart, TimeSpan duration)
        {
            if (duration < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), "The working duration cannot be negative.");
            }

            var start = DateTime.SpecifyKind(utcStart, DateTimeKind.Utc);

            if (duration == TimeSpan.Zero)
            {
                return start;
            }

            if (!HasWorkingTime)
            {
                throw new InvalidOperationException("The calendar has no working time.");
            }

            var remaining = duration;
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(start, Zone));

            for (var day = 0; day < MaximumSearchDays; day++, date = date.AddDays(1))
            {
                if (holidays.Contains(date) || !byDay.TryGetValue(date.DayOfWeek, out var intervals))
                {
                    continue;
                }

                foreach (var interval in intervals)
                {
                    var opens = ToUtc(date, interval.StartMinute);
                    var closes = ToUtc(date, interval.EndMinute);

                    if (closes <= start)
                    {
                        continue;
                    }

                    var from = opens > start ? opens : start;
                    var available = closes - from;

                    if (available <= TimeSpan.Zero)
                    {
                        continue;
                    }

                    if (remaining <= available)
                    {
                        return from + remaining;
                    }

                    remaining -= available;
                }
            }

            throw new InvalidOperationException("The working duration is too long to find within ten years.");
        }

        public bool IsWorking(DateTime utc)
        {
            var instant = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant, Zone));

            return !holidays.Contains(date) && byDay.TryGetValue(date.DayOfWeek, out var intervals)
                                            && intervals.Any(i => instant >= ToUtc(date, i.StartMinute)
                                                                  && instant < ToUtc(date, i.EndMinute));
        }

        private DateTime ToUtc(DateOnly date, int minute)
        {
            var local = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue).AddMinutes(minute),
                DateTimeKind.Unspecified);

            return DateTime.SpecifyKind(local - Zone.GetUtcOffset(local), DateTimeKind.Utc);
        }
    }
}
