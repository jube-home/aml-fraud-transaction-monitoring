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
using log4net;

namespace Jube.App.Code
{
    public static class HostedServiceSettings
    {
        public static long Number(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, string name,
            long fallback)
        {
            var text = dynamicEnvironment.AppSettings(name);

            if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= 0)
            {
                return value;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"HostedServiceSettings: the setting {name} is '{text}', which is not a non-negative whole number, so the default of {fallback} is used.");
            }

            return fallback;
        }
    }
}
