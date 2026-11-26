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
using System.Collections.Generic;

namespace Jube.DynamicEnvironment
{
    public static class LegacyRespSettingAliases
    {
        private static readonly Dictionary<string, string> names = new(StringComparer.Ordinal)
        {
            { "RedisConnectionString", "RespConnectionString" },
            { "RedisSentinelConnectTimeout", "RespSentinelConnectTimeout" },
            { "RedisSentinelSyncTimeout", "RespSentinelSyncTimeout" },
            { "RedisSentinelConnectRetry", "RespSentinelConnectRetry" },
            { "RedisReconnectRetryBaseDelay", "RespReconnectRetryBaseDelay" },
            { "RedisReconnectRetryMaxDelay", "RespReconnectRetryMaxDelay" },
            { "RedisBacklogFailFast", "RespBacklogFailFast" },
            { "RedisCommandFlag", "RespCommandFlag" },
            { "RedisMessagePackCompression", "RespMessagePackCompression" },
            { "RedisStorePayloadCountsAndBytes", "RespStorePayloadCountsAndBytes" },
            { "RedisPublishSubscribeEvents", "RespPublishSubscribeEvents" },
            { "RedisBackplane", "RespBackplane" },
            { "DataProtectionRedisBackplane", "DataProtectionRespBackplane" },
            { "RedisHsetOffloadToPostgres", "RespHsetOffloadToPostgres" }
        };

        public static IReadOnlyDictionary<string, string> Names => names;

        public static string CurrentName(string name)
        {
            return names.GetValueOrDefault(name);
        }
    }
}
