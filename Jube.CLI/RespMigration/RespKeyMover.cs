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

namespace Jube.CLI.RespMigration
{
    using System.Diagnostics;
    using Models;
    using StackExchange.Redis;

    public sealed class RespKeyMover(
        RespStore source,
        RespStore target,
        RespMigrationOptions options,
        RespCopyResult result)
    {
        public async Task CopyAsync(RedisKey key, CancellationToken token)
        {
            var from = source.Database;
            var to = target.Database;
            var name = RespKeyNames.Render(key);

            var type = await from.KeyTypeAsync(key).ConfigureAwait(false);

            if (type == RedisType.None)
            {
                result.CountExpired();

                return;
            }

            if (!RespKeyDigester.IsSupported(type))
            {
                result.AddUnsupported(name, type.ToString());

                return;
            }

            var started = Stopwatch.GetTimestamp();
            var timeToLive = await source.PttlAsync(key).ConfigureAwait(false);

            if (timeToLive is -2 or 0)
            {
                result.CountExpired();

                return;
            }

            if (options.Overwrite)
            {
                await to.KeyDeleteAsync(key).ConfigureAwait(false);
            }
            else if (await to.KeyExistsAsync(key).ConfigureAwait(false))
            {
                result.CountAlreadyPresent();

                return;
            }

            var applied = false;

            try
            {
                long elements;

                if (type == RedisType.String)
                {
                    var remaining = Remaining(timeToLive, started);

                    if (remaining == 0)
                    {
                        result.CountExpired();

                        return;
                    }

                    (elements, applied) = await CopyStringAsync(from, to, key, remaining, token)
                        .ConfigureAwait(false);
                }
                else
                {
                    elements = type switch
                    {
                        RedisType.Hash => await CopyHashAsync(from, to, key, token).ConfigureAwait(false),
                        RedisType.Set => await CopySetAsync(from, to, key, token).ConfigureAwait(false),
                        RedisType.SortedSet => await CopySortedSetAsync(from, to, key, token).ConfigureAwait(false),
                        _ => await CopyListAsync(from, to, key, token).ConfigureAwait(false)
                    };
                }

                if (elements == 0)
                {
                    await to.KeyDeleteAsync(key).ConfigureAwait(false);
                    result.CountExpired();

                    return;
                }

                if (timeToLive > 0 && !applied)
                {
                    var remaining = Remaining(timeToLive, started);

                    if (remaining == 0)
                    {
                        await to.KeyDeleteAsync(key).ConfigureAwait(false);
                        result.CountExpired();

                        return;
                    }

                    var set = (long)await to.ExecuteAsync("PEXPIRE", key, remaining).ConfigureAwait(false);

                    if (set == 0)
                    {
                        result.CountExpired();

                        return;
                    }
                }
            }
            catch
            {
                await DeletePartialAsync(to, key).ConfigureAwait(false);

                throw;
            }

            if (timeToLive > 0)
            {
                result.CountTimeToLive();
            }

            result.Copied.Add(type.ToString());
        }

        private static long Remaining(long timeToLive, long started)
        {
            if (timeToLive < 0)
            {
                return -1;
            }

            var elapsed = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var remaining = timeToLive - elapsed;

            return remaining > 0 ? remaining : 0;
        }

        private static async Task DeletePartialAsync(IDatabase to, RedisKey key)
        {
            try
            {
                await to.KeyDeleteAsync(key).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (RedisException)
            {
            }
        }

        private async Task<(long Elements, bool ExpiryApplied)> CopyStringAsync(IDatabase from, IDatabase to,
            RedisKey key, long remaining, CancellationToken token)
        {
            var length = await from.StringLengthAsync(key).ConfigureAwait(false);
            var expiry = remaining > 0
                ? new Expiration(TimeSpan.FromMilliseconds(remaining))
                : Expiration.Default;

            if (length <= options.StringPageBytes)
            {
                var value = await from.StringGetAsync(key).ConfigureAwait(false);

                if (value.IsNull)
                {
                    return (0, false);
                }

                await to.StringSetAsync(key, value, expiry).ConfigureAwait(false);

                return (1, remaining > 0);
            }

            for (long start = 0; start < length; start += options.StringPageBytes)
            {
                token.ThrowIfCancellationRequested();

                var end = Math.Min(start + options.StringPageBytes, length) - 1;
                var page = await from.StringGetRangeAsync(key, start, end).ConfigureAwait(false);

                if (page.IsNull)
                {
                    return (0, false);
                }

                if (start == 0)
                {
                    await to.StringSetAsync(key, page).ConfigureAwait(false);
                }
                else
                {
                    await to.StringAppendAsync(key, page).ConfigureAwait(false);
                }
            }

            return (1, false);
        }

        private async Task<long> CopyHashAsync(IDatabase from, IDatabase to, RedisKey key, CancellationToken token)
        {
            var buffer = new List<HashEntry>(options.PageSize);
            long total = 0;

            await foreach (var entry in from.HashScanAsync(key, pageSize: options.PageSize)
                               .WithCancellation(token).ConfigureAwait(false))
            {
                buffer.Add(entry);

                if (buffer.Count < options.PageSize)
                {
                    continue;
                }

                await to.HashSetAsync(key, [.. buffer]).ConfigureAwait(false);
                total += buffer.Count;
                buffer.Clear();
            }

            if (buffer.Count <= 0)
            {
                return total;
            }

            await to.HashSetAsync(key, [.. buffer]).ConfigureAwait(false);
            total += buffer.Count;

            return total;
        }

        private async Task<long> CopySetAsync(IDatabase from, IDatabase to, RedisKey key, CancellationToken token)
        {
            var buffer = new List<RedisValue>(options.PageSize);
            long total = 0;

            await foreach (var member in from.SetScanAsync(key, pageSize: options.PageSize)
                               .WithCancellation(token).ConfigureAwait(false))
            {
                buffer.Add(member);

                if (buffer.Count < options.PageSize)
                {
                    continue;
                }

                await to.SetAddAsync(key, [.. buffer]).ConfigureAwait(false);
                total += buffer.Count;
                buffer.Clear();
            }

            if (buffer.Count <= 0)
            {
                return total;
            }

            await to.SetAddAsync(key, [.. buffer]).ConfigureAwait(false);
            total += buffer.Count;

            return total;
        }

        private async Task<long> CopySortedSetAsync(IDatabase from, IDatabase to, RedisKey key,
            CancellationToken token)
        {
            long start = 0;
            long total = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                var page = await from
                    .SortedSetRangeByRankWithScoresAsync(key, start, start + options.PageSize - 1)
                    .ConfigureAwait(false);

                if (page.Length > 0)
                {
                    await to.SortedSetAddAsync(key, page).ConfigureAwait(false);
                    total += page.Length;
                }

                if (page.Length < options.PageSize)
                {
                    return total;
                }

                start += options.PageSize;
            }
        }

        private async Task<long> CopyListAsync(IDatabase from, IDatabase to, RedisKey key, CancellationToken token)
        {
            long start = 0;
            long total = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                var page = await from.ListRangeAsync(key, start, start + options.PageSize - 1)
                    .ConfigureAwait(false);

                if (page.Length > 0)
                {
                    await to.ListRightPushAsync(key, page).ConfigureAwait(false);
                    total += page.Length;
                }

                if (page.Length < options.PageSize)
                {
                    return total;
                }

                start += options.PageSize;
            }
        }
    }
}