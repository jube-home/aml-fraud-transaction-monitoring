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

namespace Jube.Data.Context
{
    using System;
    using System.Runtime.CompilerServices;

    public static class UtcTimestampStorage
    {
        public const string TimeZoneVariable = "TZ";
        public const string Utc = "UTC";
        public const string NpgsqlLegacyTimestampSwitch = "Npgsql.EnableLegacyTimestampBehavior";

        private static TimeZoneInfo hostTimeZone;

        public static TimeZoneInfo HostTimeZone
        {
            get { return hostTimeZone ?? TimeZoneInfo.Local; }
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        public static void Apply()
        {
            hostTimeZone ??= TimeZoneInfo.Local;
            Environment.SetEnvironmentVariable(TimeZoneVariable, Utc);
            TimeZoneInfo.ClearCachedData();
            AppContext.SetSwitch(NpgsqlLegacyTimestampSwitch, true);
        }
    }
}