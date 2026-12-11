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
using System.Linq;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure.ModelScaffolding
{
    public static class ModelScaffoldRespState
    {
        public static async Task PurgeAsync(int tenantRegistryId, Guid entityAnalysisModelGuid)
        {
            var options = ConfigurationOptions.Parse(ModelEngineHost.RespConnectionString);
            options.AbortOnConnectFail = false;

            await using var multiplexer = await ConnectionMultiplexer.ConnectAsync(options).ConfigureAwait(false);

            if (!multiplexer.IsConnected)
            {
                return;
            }

            var database = multiplexer.GetDatabase();
            string[] owners =
            [
                $"{tenantRegistryId}:{entityAnalysisModelGuid:N}", $"{tenantRegistryId}:{entityAnalysisModelGuid:D}"
            ];

            foreach (var server in multiplexer.GetServers().Where(s => s is { IsConnected: true, IsReplica: false }))
            {
                foreach (var owner in owners)
                {
                    foreach (var pattern in new[] { $"*:{owner}*", $"*{{{owner}}}*" })
                    {
                        var keys = new List<RedisKey>();

                        await foreach (var key in server.KeysAsync(database.Database, pattern).ConfigureAwait(false))
                        {
                            keys.Add(key);
                        }

                        foreach (var key in keys)
                        {
                            await database.KeyDeleteAsync(key).ConfigureAwait(false);
                        }
                    }
                }
            }
        }
    }
}
