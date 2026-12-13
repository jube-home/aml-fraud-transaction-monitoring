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
using System.Linq;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public static class RespKeyCopier
    {
        public static async Task<int> CopyAsync(ConnectionMultiplexer source, ConnectionMultiplexer target,
            int database)
        {
            var from = source.GetDatabase(database);
            var to = target.GetDatabase(database);
            var server = source.GetServers().First(f => f is { IsConnected: true, IsReplica: false });
            var copied = 0;

            await foreach (var key in server.KeysAsync(database, "*"))
            {
                var type = await from.KeyTypeAsync(key);
                var timeToLive = await from.KeyTimeToLiveAsync(key);

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (type)
                {
                    case RedisType.String:
                        var text = await from.StringGetAsync(key);

                        if (!text.HasValue)
                        {
                            continue;
                        }

                        await to.StringSetAsync(key, text);
                        break;
                    case RedisType.Hash:
                        var entries = await from.HashGetAllAsync(key);

                        if (entries.Length == 0)
                        {
                            continue;
                        }

                        await to.HashSetAsync(key, entries);
                        break;
                    case RedisType.Set:
                        var members = await from.SetMembersAsync(key);

                        if (members.Length == 0)
                        {
                            continue;
                        }

                        await to.SetAddAsync(key, members);
                        break;
                    case RedisType.SortedSet:
                        var scored = await from.SortedSetRangeByRankWithScoresAsync(key);

                        if (scored.Length == 0)
                        {
                            continue;
                        }

                        await to.SortedSetAddAsync(key, scored);
                        break;
                    case RedisType.List:
                        var items = await from.ListRangeAsync(key);

                        if (items.Length == 0)
                        {
                            continue;
                        }

                        await to.ListRightPushAsync(key, items);
                        break;
                    case RedisType.None:
                        continue;
                    default:
                        throw new NotSupportedException($"The copier has no case for the type {type} of key {key}.");
                }

                if (timeToLive.HasValue)
                {
                    await to.KeyExpireAsync(key, timeToLive);
                }

                copied++;
            }

            return copied;
        }
    }
}