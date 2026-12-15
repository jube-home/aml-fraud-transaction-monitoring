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

using System.Globalization;

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "Replaces the value being tested with the text read as a date using the invariant culture; text that is not a date errors the pipeline rather than throwing.")]
        public static Flow<DateTime> ParseDate(this Flow<string?> flow)
        {
            if (flow.IsDecided)
            {
                return flow.Carry(DateTime.MinValue);
            }

            return DateTime.TryParse(flow.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? flow.Carry(parsed)
                : flow.Carry(DateTime.MinValue).Decide(FlowOutcome.Errored, "Value could not be parsed as a date.");
        }

        [Description(
            "Begins a pipeline from the value. Replaces the value being tested with the text read as a date using the invariant culture; text that is not a date errors the pipeline rather than throwing.")]
        public static Flow<DateTime> ParseDate(this string? value)
        {
            return value.Start().ParseDate();
        }
    }
}