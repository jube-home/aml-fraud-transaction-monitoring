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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "Replaces the value being tested with the time converted to the named time zone; an unknown zone errors the pipeline.")]
        public static Flow<DateTime> ToZone(this Flow<DateTime> flow,
            [Description("The IANA or Windows time zone id, for example Europe/London.")]
            string? zoneId)
        {
            if (flow.IsDecided)
            {
                return flow;
            }

            var local = FlowPredicates.ConvertToZone(flow.Value, zoneId);

            return local is null
                ? flow.Decide(FlowOutcome.Errored, "Time zone could not be resolved.")
                : flow.Carry(local.Value);
        }

        [Description(
            "Begins a pipeline from the value. Replaces the value being tested with the time converted to the named time zone; an unknown zone errors the pipeline.")]
        public static Flow<DateTime> ToZone(this DateTime value,
            [Description("The IANA or Windows time zone id, for example Europe/London.")]
            string? zoneId)
        {
            return value.Start().ToZone(zoneId);
        }
    }
}