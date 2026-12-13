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
    using System.Buffers.Binary;
    using System.Runtime.CompilerServices;
    using System.Security.Cryptography;
    using Exceptions;
    using Models;
    using StackExchange.Redis;

    public sealed class RespKeyDigester(RespMigrationOptions options)
    {
        public static bool IsSupported(RedisType type)
        {
            return type is RedisType.String or RedisType.Hash or RedisType.Set or RedisType.SortedSet
                or RedisType.List;
        }

        public static byte[] KeyDigest(RedisKey key, RedisType type, byte[] content)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            AppendLengthPrefixed(hash, RespKeyNames.Bytes(key));
            hash.AppendData([(byte)type]);
            hash.AppendData(content);

            return hash.GetHashAndReset();
        }

        public async Task<byte[]?> DigestAsync(IDatabase database, RedisKey key, RedisType type,
            CancellationToken token)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            return type switch
            {
                RedisType.String => await StringAsync(database, key, token).ConfigureAwait(false),
                RedisType.Hash => await UnorderedAsync((byte)'H', () => HashEntryDigestsAsync(database, key, token),
                    () => database.HashLengthAsync(key)).ConfigureAwait(false),
                RedisType.Set => await UnorderedAsync((byte)'T', () => SetMemberDigestsAsync(database, key, token),
                    () => database.SetLengthAsync(key)).ConfigureAwait(false),
                RedisType.SortedSet => await SortedSetAsync(database, key, token).ConfigureAwait(false),
                RedisType.List => await ListAsync(database, key, token).ConfigureAwait(false),
                _ => throw new NotSupportedException($"Type {type} has no digest.")
            };
        }

        private static void AppendLengthPrefixed(IncrementalHash hash, ReadOnlySpan<byte> value)
        {
            Span<byte> length = stackalloc byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, value.Length);
            hash.AppendData(length);
            hash.AppendData(value);
        }

        private static byte[] EntryDigest(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second, bool hasSecond)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            AppendLengthPrefixed(hash, first);

            if (hasSecond)
            {
                AppendLengthPrefixed(hash, second);
            }

            return hash.GetHashAndReset();
        }

        private static byte[] Bytes(RedisValue value)
        {
            return (byte[]?)value ?? [];
        }

        private async Task<byte[]?> StringAsync(IDatabase database, RedisKey key, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var length = await database.StringLengthAsync(key).ConfigureAwait(false);

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData([(byte)'S']);

            if (length <= options.StringPageBytes)
            {
                var value = await database.StringGetAsync(key).ConfigureAwait(false);

                if (value.IsNull)
                {
                    return null;
                }

                hash.AppendData(Bytes(value));

                return hash.GetHashAndReset();
            }

            for (long start = 0; start < length; start += options.StringPageBytes)
            {
                token.ThrowIfCancellationRequested();

                var end = Math.Min(start + options.StringPageBytes, length) - 1;
                var page = await database.StringGetRangeAsync(key, start, end).ConfigureAwait(false);

                if (page.IsNull)
                {
                    return null;
                }

                hash.AppendData(Bytes(page));
            }

            return hash.GetHashAndReset();
        }

        private async IAsyncEnumerable<byte[]> HashEntryDigestsAsync(IDatabase database, RedisKey key,
            [EnumeratorCancellation] CancellationToken token)
        {
            await foreach (var entry in database.HashScanAsync(key, pageSize: options.PageSize)
                               .WithCancellation(token).ConfigureAwait(false))
            {
                yield return EntryDigest(Bytes(entry.Name), Bytes(entry.Value), true);
            }
        }

        private async IAsyncEnumerable<byte[]> SetMemberDigestsAsync(IDatabase database, RedisKey key,
            [EnumeratorCancellation] CancellationToken token)
        {
            await foreach (var member in database.SetScanAsync(key, pageSize: options.PageSize)
                               .WithCancellation(token).ConfigureAwait(false))
            {
                yield return EntryDigest(Bytes(member), [], false);
            }
        }

        private static async Task<byte[]?> UnorderedAsync(byte tag, Func<IAsyncEnumerable<byte[]>> entries,
            Func<Task<long>> length)
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var deduplicate = attempt == 1;
                var seen = deduplicate ? new HashSet<string>(StringComparer.Ordinal) : null;
                var accumulator = new RespMultisetDigest();

                await foreach (var entry in entries().ConfigureAwait(false))
                {
                    if (seen != null && !seen.Add(Convert.ToBase64String(entry)))
                    {
                        continue;
                    }

                    accumulator.Add(entry);
                }

                var expected = await length().ConfigureAwait(false);

                if (accumulator.Count == expected)
                {
                    return expected == 0 ? null : accumulator.Finish(tag);
                }
            }

            throw new RespKeyChangedException();
        }

        private async Task<byte[]?> SortedSetAsync(IDatabase database, RedisKey key, CancellationToken token)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData([(byte)'Z']);

            var score = new byte[8];
            long start = 0;
            long total = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                var page = await database
                    .SortedSetRangeByRankWithScoresAsync(key, start, start + options.PageSize - 1)
                    .ConfigureAwait(false);

                foreach (var entry in page)
                {
                    AppendLengthPrefixed(hash, Bytes(entry.Element));

                    var value = entry.Score == 0 ? 0d : entry.Score;
                    BinaryPrimitives.WriteInt64LittleEndian(score, BitConverter.DoubleToInt64Bits(value));
                    hash.AppendData(score);
                }

                total += page.Length;

                if (page.Length < options.PageSize)
                {
                    break;
                }

                start += options.PageSize;
            }

            return total == 0 ? null : hash.GetHashAndReset();
        }

        private async Task<byte[]?> ListAsync(IDatabase database, RedisKey key, CancellationToken token)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            hash.AppendData([(byte)'L']);

            long start = 0;
            long total = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                var page = await database.ListRangeAsync(key, start, start + options.PageSize - 1)
                    .ConfigureAwait(false);

                foreach (var element in page)
                {
                    AppendLengthPrefixed(hash, Bytes(element));
                }

                total += page.Length;

                if (page.Length < options.PageSize)
                {
                    break;
                }

                start += options.PageSize;
            }

            return total == 0 ? null : hash.GetHashAndReset();
        }
    }
}