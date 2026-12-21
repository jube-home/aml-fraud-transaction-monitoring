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

namespace Jube.Data.Extraction
{
    using System;
    using System.Linq;
    using System.Text;

    public static class ExtractionStepEvaluator
    {
        public const string TrimCharacters = " \t\n\r\f\v ";

        public static object Apply(string step, object value, object[] operands)
        {
            if (value is null || operands.Any(o => o is null))
            {
                return null;
            }

            try
            {
                return step switch
                {
                    "add" => Bounded(N(value) + N(operands[0])),
                    "subtract" => Bounded(N(value) - N(operands[0])),
                    "multiply" => Bounded(N(value) * N(operands[0])),
                    "divide" => N(operands[0]) == 0m ? null : Bounded(N(value) / N(operands[0])),
                    "percent_of" => N(operands[0]) == 0m ? null : Bounded(100m * N(value) / N(operands[0])),
                    "absolute" => Bounded(Math.Abs(N(value))),
                    "round" => Bounded(Math.Round(N(value), (int)N(operands[0]), MidpointRounding.ToEven)),
                    "min_with" => Bounded(Math.Min(N(value), N(operands[0]))),
                    "max_with" => Bounded(Math.Max(N(value), N(operands[0]))),
                    "clamp" => Bounded(N(value) < N(operands[0]) ? N(operands[0]) :
                        N(value) > N(operands[1]) ? N(operands[1]) : N(value)),
                    "from_minor_units" => Bounded(N(value) / Power((int)N(operands[0]))),
                    "upper" => ((string)value).ToUpperInvariant(),
                    "lower" => ((string)value).ToLowerInvariant(),
                    "trim" => ((string)value).Trim(TrimCharacters.ToCharArray()),
                    "left" => Slice((string)value, 0, (int)N(operands[0])),
                    "right" => Slice((string)value, Length((string)value) - (int)N(operands[0]), (int)N(operands[0])),
                    "keep_last" => Mask((string)value, (int)N(operands[0])),
                    "replace" => ((string)value).Replace((string)operands[0], (string)operands[1],
                        StringComparison.Ordinal),
                    "length" => (decimal)Length((string)value),
                    "start_of_day" => D(value).Date,
                    "start_of_month" => new DateTime(D(value).Year, D(value).Month, 1, 0, 0, 0, DateTimeKind.Utc),
                    "start_of_year" => new DateTime(D(value).Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    "hour_of_day" => (decimal)D(value).Hour,
                    "day_of_week" => (decimal)(int)D(value).DayOfWeek,
                    "days_between" => Bounded((D(operands[0]).Ticks - D(value).Ticks) / (decimal)TimeSpan.TicksPerDay),
                    "hours_between" => Bounded((D(operands[0]).Ticks - D(value).Ticks) /
                                               (decimal)TimeSpan.TicksPerHour),
                    _ => null
                };
            }
            catch (Exception e) when (e is OverflowException or InvalidCastException or ArgumentException)
            {
                return null;
            }
        }

        private static decimal? Bounded(decimal value)
        {
            return ExtractionValues.BoundedOrNull(value);
        }

        private static decimal N(object value)
        {
            return (decimal)value;
        }

        private static DateTime D(object value)
        {
            return (DateTime)value;
        }

        private static decimal Power(int exponent)
        {
            return Enumerable.Range(0, exponent).Aggregate(1m, (power, _) => power * 10m);
        }

        private static int Length(string value)
        {
            return value.EnumerateRunes().Count();
        }

        private static string Slice(string value, int start, int count)
        {
            var builder = new StringBuilder();

            foreach (var rune in value.EnumerateRunes().Skip(Math.Max(0, start)).Take(count))
            {
                builder.Append(rune.ToString());
            }

            return builder.ToString();
        }

        private static string Mask(string value, int visible)
        {
            var length = Length(value);

            return length <= visible
                ? value
                : new string('*', length - visible) + Slice(value, length - visible, visible);
        }
    }
}