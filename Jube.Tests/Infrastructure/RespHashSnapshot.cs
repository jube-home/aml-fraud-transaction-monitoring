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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.Transient;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public static class RespHashSnapshot
    {
        private const int Chunk = 500;

        public static HashEntry[] Entries(int count, int largeBytes = 0)
        {
            var random = new Random(count + largeBytes + 17);

            return
            [
                .. Enumerable.Range(0, count).Select(index =>
                {
                    var length = index switch
                    {
                        0 when largeBytes > 0 => largeBytes,
                        1 => 0,
                        2 => 1,
                        _ => random.Next(2, 600)
                    };

                    var bytes = new byte[length];
                    random.NextBytes(bytes);

                    return new HashEntry(Guid.NewGuid().ToString("N"), bytes);
                })
            ];
        }

        public static async Task<Dictionary<string, string>> SeedAsync(IDatabase database, RedisKey key,
            HashEntry[] entries)
        {
            foreach (var chunk in entries.Chunk(Chunk))
            {
                await TransientStep.RetryAsync(() => database.HashSetAsync(key, chunk), TransientFault.Resp);
            }

            return entries.ToDictionary(entry => entry.Name.ToString(), entry => Fingerprint(entry.Value));
        }

        public static string Fingerprint(RedisValue value)
        {
            var bytes = (byte[]?)value ?? [];

            return $"{bytes.Length}:{Convert.ToHexString(SHA256.HashData(bytes))}";
        }

        public static async Task ShouldHaveLostNothingAsync(IDatabase database, RedisKey key,
            Dictionary<string, string> expected)
        {
            foreach (var chunk in expected.Chunk(Chunk))
            {
                RedisValue[] names = [.. chunk.Select(pair => (RedisValue)pair.Key)];
                var strings = await TransientStep.RetryAsync(
                    () => Task.WhenAll(chunk.Select(pair => database.StringGetAsync($"{key}:{pair.Key}"))),
                    TransientFault.Resp);
                var fields = await TransientStep.RetryAsync(() => database.HashGetAsync(key, names),
                    TransientFault.Resp);

                for (var i = 0; i < chunk.Length; i++)
                {
                    var held = fields[i].IsNull ? strings[i] : fields[i];

                    held.IsNull.Should().BeFalse($"the field {chunk[i].Key} is in the hash or in its own string");
                    Fingerprint(held).Should().Be(chunk[i].Value);
                }
            }
        }

        public static async Task ShouldHaveMovedAsync(IConnectionMultiplexer multiplexer, RedisKey key,
            Dictionary<string, string> expected)
        {
            var database = multiplexer.GetDatabase();

            (await TransientStep.RetryAsync(() => database.KeyExistsAsync(key), TransientFault.Resp)).Should()
                .BeFalse($"the hash {key} is gone once emptied");

            foreach (var chunk in expected.Chunk(Chunk))
            {
                var strings = await TransientStep.RetryAsync(
                    () => Task.WhenAll(chunk.Select(pair => database.StringGetAsync($"{key}:{pair.Key}"))),
                    TransientFault.Resp);

                for (var i = 0; i < chunk.Length; i++)
                {
                    strings[i].IsNull.Should().BeFalse($"the field {chunk[i].Key} has its own string");
                    Fingerprint(strings[i]).Should().Be(chunk[i].Value);
                }
            }

            var server = multiplexer.GetServer(multiplexer.GetEndPoints()[0]);
            var count = 0;

            await foreach (var _ in server.KeysAsync(database.Database, $"{key}:*", 1000))
            {
                count++;
            }

            count.Should().Be(expected.Count);
        }

        public static async Task DeleteAsync(IConnectionMultiplexer multiplexer, string keyPrefix)
        {
            var database = multiplexer.GetDatabase();
            var server = multiplexer.GetServer(multiplexer.GetEndPoints()[0]);
            var keys = new List<RedisKey>();

            await foreach (var key in server.KeysAsync(database.Database, $"{keyPrefix}*", 1000))
            {
                keys.Add(key);
            }

            foreach (var chunk in keys.Chunk(Chunk))
            {
                await TransientStep.RetryAsync(() => Task.WhenAll(chunk.Select(key => database.KeyDeleteAsync(key))),
                    TransientFault.Resp);
            }
        }
    }
}