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

using Jube.DynamicEnvironment;
using log4net;

namespace Jube.Service.Query.Health.Models
{
    public sealed record HealthOptions(
        int WindowMinutes,
        int MaxConcurrentSources,
        int MaxConcurrentRequests,
        TimeSpan GateWait,
        TimeSpan SourceTimeout,
        TimeSpan Timeout,
        TimeSpan Cache)
    {
        public static HealthOptions Default { get; } = new(5, 4, 1, TimeSpan.FromSeconds(60),
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(10));

        public static HealthOptions From(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            return new HealthOptions(
                (int)Math.Clamp(Number(dynamicEnvironment, log, "HealthWindowMinutes", Default.WindowMinutes), 1, 60),
                (int)Math.Clamp(Number(dynamicEnvironment, log, "HealthMaxConcurrentSources",
                    Default.MaxConcurrentSources), 1, 64),
                (int)Math.Clamp(Number(dynamicEnvironment, log, "HealthMaxConcurrentRequests",
                    Default.MaxConcurrentRequests), 1, 64),
                Milliseconds(dynamicEnvironment, log, "HealthGateWaitMilliseconds", Default.GateWait),
                Milliseconds(dynamicEnvironment, log, "HealthSourceTimeoutMilliseconds", Default.SourceTimeout),
                Milliseconds(dynamicEnvironment, log, "HealthTimeoutMilliseconds", Default.Timeout),
                Milliseconds(dynamicEnvironment, log, "HealthCacheMilliseconds", Default.Cache));
        }

        private static long Number(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, string name,
            long fallback)
        {
            return DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, name, fallback);
        }

        private static TimeSpan Milliseconds(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log,
            string name, TimeSpan fallback)
        {
            return TimeSpan.FromMilliseconds(Number(dynamicEnvironment, log, name, (long)fallback.TotalMilliseconds));
        }
    }
}
