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
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using StackExchange.Redis;

namespace Jube.Test.Service.Reprocessing
{
    public static class ReplayRespSnapshot
    {
        public static async Task<SortedDictionary<string, string>> TakeAsync(ModelScaffold scaffold, string contains)
        {
            await using var multiplexer =
                await TransientStep.RetryAsync(
                    () => ConnectionMultiplexer.ConnectAsync(ModelEngineHost.RespConnectionString + ",allowAdmin=true"),
                    TransientFault.Resp);

            var database = multiplexer.GetDatabase();
            var server = multiplexer.GetServer(multiplexer.GetEndPoints()[0]);
            var snapshot = new SortedDictionary<string, string>(StringComparer.Ordinal);

            await foreach (var key in server.KeysAsync(
                               pattern: $"*{scaffold.TenantRegistryId}*{scaffold.ModelGuid:N}*"))
            {
                var name = key.ToString();

                if (!name.Contains(contains, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                snapshot[name] = await ReadAsync(database, key);
            }

            return snapshot;
        }

        public static async Task<int> DeleteAsync(ModelScaffold scaffold, string contains)
        {
            await using var multiplexer =
                await TransientStep.RetryAsync(
                    () => ConnectionMultiplexer.ConnectAsync(ModelEngineHost.RespConnectionString + ",allowAdmin=true"),
                    TransientFault.Resp);

            var database = multiplexer.GetDatabase();
            var server = multiplexer.GetServer(multiplexer.GetEndPoints()[0]);
            var deleted = 0;

            await foreach (var key in server.KeysAsync(
                               pattern: $"*{scaffold.TenantRegistryId}*{scaffold.ModelGuid:N}*"))
            {
                if (key.ToString().Contains(contains, StringComparison.OrdinalIgnoreCase)
                    && await database.KeyDeleteAsync(key))
                {
                    deleted++;
                }
            }

            return deleted;
        }

        private static async Task<string> ReadAsync(IDatabase database, RedisKey key)
        {
            return await database.KeyTypeAsync(key) switch
            {
                RedisType.String => (await database.StringGetAsync(key)).ToString(),
                RedisType.Hash => string.Join("|", (await database.HashGetAllAsync(key))
                    .OrderBy(e => e.Name.ToString(), StringComparer.Ordinal)
                    .Select(e => $"{e.Name}={e.Value}")),
                RedisType.Set => string.Join("|", (await database.SetMembersAsync(key)).Select(m => m.ToString())
                    .OrderBy(m => m, StringComparer.Ordinal)),
                RedisType.SortedSet => string.Join("|", (await database.SortedSetRangeByRankWithScoresAsync(key))
                    .Select(e => $"{e.Element}={e.Score}").OrderBy(m => m, StringComparer.Ordinal)),
                RedisType.List => string.Join("|", (await database.ListRangeAsync(key)).Select(m => m.ToString())),
                _ => string.Empty
            };
        }
    }
}