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

using System.Globalization;

namespace Jube.Service.Process.Models
{
    public sealed record ActivationRuleProcessLimits(
        int MaxStartsPerMinute = ActivationRuleProcessLimits.DefaultMaxStartsPerMinute,
        int MaxConcurrentInstances = ActivationRuleProcessLimits.DefaultMaxConcurrentInstances)
    {
        public const string MaxStartsPerMinuteSetting = "ProcessActivationRuleMaxStartsPerMinute";
        public const string MaxConcurrentInstancesSetting = "ProcessActivationRuleMaxConcurrentInstances";
        public const int DefaultMaxStartsPerMinute = 600;
        public const int DefaultMaxConcurrentInstances = 1000;

        public static ActivationRuleProcessLimits FromSettings(Func<string, string?> setting)
        {
            return new ActivationRuleProcessLimits(
                Read(setting(MaxStartsPerMinuteSetting), DefaultMaxStartsPerMinute),
                Read(setting(MaxConcurrentInstancesSetting), DefaultMaxConcurrentInstances));
        }

        private static int Read(string? value, int fallback)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                   && parsed > 0
                ? parsed
                : fallback;
        }
    }
}
