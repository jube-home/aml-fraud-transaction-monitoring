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

namespace Jube.Data.Helpers
{
    public static class IntervalDuration
    {
        private const double MinutesPerHour = 60;
        private const double MinutesPerDay = 1440;
        private const double MinutesPerMonth = 43_200;
        private const double MinutesPerYear = 525_600;

        public static double? Minutes(string interval, int? value)
        {
            if (value is null)
            {
                return null;
            }

            return interval switch
            {
                "s" => value.Value / 60d,
                "n" => value.Value,
                "h" => value.Value * MinutesPerHour,
                "d" => value.Value * MinutesPerDay,
                "m" => value.Value * MinutesPerMonth,
                "y" => value.Value * MinutesPerYear,
                _ => null
            };
        }

        public static double? Days(string interval, int? value)
        {
            return Minutes(interval, value) / MinutesPerDay;
        }

        public static int? WholeMinutes(string interval, int? value)
        {
            return Whole(Minutes(interval, value));
        }

        public static int? WholeHours(string interval, int? value)
        {
            return Whole(Minutes(interval, value) / MinutesPerHour);
        }

        public static int? WholeDays(string interval, int? value)
        {
            return Whole(Days(interval, value));
        }

        public static (string Interval, int Value)? FromMinutes(int? minutes)
        {
            if (minutes is null)
            {
                return null;
            }

            if (minutes.Value % 1440 == 0)
            {
                return ("d", minutes.Value / 1440);
            }

            return minutes.Value % 60 == 0 ? ("h", minutes.Value / 60) : ("n", minutes.Value);
        }

        public static (string Interval, int Value)? FromHours(int? hours)
        {
            if (hours is null)
            {
                return null;
            }

            return hours.Value % 24 == 0 ? ("d", hours.Value / 24) : ("h", hours.Value);
        }

        public static (string Interval, int Value)? FromDays(int? days)
        {
            return days is null ? null : ("d", days.Value);
        }

        public static (string Interval, int Value)? FromFractionalDays(double? days)
        {
            if (days is null || !double.IsFinite(days.Value) || Math.Abs(days.Value) > int.MaxValue / 24d)
            {
                return null;
            }

            return double.IsInteger(days.Value)
                ? ("d", (int)days.Value)
                : ("h", Math.Max(1, (int)Math.Round(days.Value * 24)));
        }

        public static bool Allowed(string interval, params string[] letters)
        {
            return interval != null && Array.IndexOf(letters, interval) >= 0;
        }

        private static int? Whole(double? amount)
        {
            if (amount is null || !double.IsInteger(amount.Value)
                               || amount.Value is < int.MinValue or > int.MaxValue)
            {
                return null;
            }

            return (int)amount.Value;
        }
    }
}
