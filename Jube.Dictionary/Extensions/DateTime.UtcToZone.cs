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
        [Description("The wall-clock time in an IANA time zone for a UTC value; throws for an unknown zone.")]
        public static DateTime UtcToZone(this DateTime @this,
            [Description("The IANA or Windows time zone id, for example Europe/London.")]
            string? zoneId)
        {
            var zone = TimeZoneSupport.Find(zoneId) ??
                       throw new TimeZoneNotFoundException($"Unknown time zone '{zoneId}'.");

            return DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(@this, DateTimeKind.Utc), zone),
                DateTimeKind.Unspecified);
        }
    }
}