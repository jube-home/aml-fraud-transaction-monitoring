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

namespace Jube.Engine.Helpers
{
    using System;
    using Jube.BackgroundJobs.PlatformHold;
    using Jube.Cache;
    using Jube.ResilientRespConnection;
    using log4net;
    using RespMessageQueue;
    using RespMessageQueue.Models;
    using RespMessageQueueSerialization;

    public static class RespMessageQueueConnectionFactory
    {
        public static RespMessageQueueConnection Create(CacheService cacheService,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            return Create(cacheService.ConnectionHolder, dynamicEnvironment, log);
        }

        public static RespMessageQueueConnection Create(RespConnectionHolder connectionHolder,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var options = new RespMessageQueueOptions
            {
                SerializerOptions = RespMessageQueueResolver.Options(dynamicEnvironment
                    .AppSettings("RespMessagePackCompression")
                    .Equals("True", StringComparison.OrdinalIgnoreCase)),
                MaximumLength = long.Parse(dynamicEnvironment.AppSettings("RespMessageQueueMaximumLength")),
                SweepSuspended = PlatformHoldGate.IsHeld
            };

            return new RespMessageQueueConnection(connectionHolder, options, log);
        }
    }
}
