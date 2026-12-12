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

using System.Globalization;
using System.Runtime.CompilerServices;
using Jube.ResilientNpgsqlConnection;
using Jube.ResilientNpgsqlConnection.Extensions.Jube.ResilientNpgsqlConnection;
using Jube.ResilientRespConnection.Interfaces;
using log4net;
using Npgsql;
using NpgsqlTypes;
using Polly;
using StackExchange.Redis;

namespace Jube.ResilientRespConnection
{
    public class ResilientRespDatabase(
        Func<IDatabase> database,
        IAsyncPolicy idempotentPolicy,
        IAsyncPolicy nonIdempotentPolicy,
        Func<string> connectionString,
        ILog log,
        bool hsetOffload)
        : IHybridResilientRespDatabase
    {
        private readonly Func<IDatabase> database = database ?? throw new ArgumentNullException(nameof(database));

        private readonly IAsyncPolicy idempotentPolicy =
            idempotentPolicy ?? throw new ArgumentNullException(nameof(idempotentPolicy));

        private readonly IAsyncPolicy nonIdempotentPolicy =
            nonIdempotentPolicy ?? throw new ArgumentNullException(nameof(nonIdempotentPolicy));

        public ResilientRespDatabase(
            IDatabase inner,
            IAsyncPolicy idempotentPolicy,
            IAsyncPolicy nonIdempotentPolicy,
            Func<string> connectionString,
            ILog log,
            bool hsetOffload)
            : this(Fixed(inner), idempotentPolicy, nonIdempotentPolicy, connectionString, log, hsetOffload)
        {
        }

        private IDatabase UnderlyingDatabase => database();

        private static RedisKey FieldKey(RedisKey key, RedisValue field)
        {
            return $"{key}:{field}";
        }

        private static Func<IDatabase> Fixed(IDatabase inner)
        {
            ArgumentNullException.ThrowIfNull(inner);

            return () => inner;
        }

        public Task<bool> KeyExistsAsync(RedisKey key, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.KeyExistsAsync(key, flags),
                new Context());
        }

        public bool KeyExists(RedisKey key, CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            return KeyExistsAsync(key, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public bool KeyRename(RedisKey key, RedisKey newKey, When when = When.Always,
            CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            return KeyRenameAsync(key, newKey, when, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public Task<bool> KeyExpireAsync(RedisKey key, TimeSpan? expiry, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.KeyExpireAsync(key, expiry, flags),
                new Context());
        }

        public Task<bool> HashSetAsync(RedisKey key, RedisValue field, RedisValue value,
            When when = When.Always, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashSetAsync(key, field, value, when);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashSetAsync(key, field, value, when, flags),
                new Context());
        }

        public void HashSet(RedisKey key, RedisValue field, RedisValue value,
            When when = When.Always, CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            HashSetAsync(key, field, value, when, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public void HashSet(RedisKey key, HashEntry[] hashFields, CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            HashSetAsync(key, hashFields, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public Task<RedisValue> HashGetAsync(RedisKey key, RedisValue field, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashGetAsync(key, field);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashGetAsync(key, field, flags),
                new Context());
        }

        public Task<RedisValue[]> HashGetAsync(RedisKey key, RedisValue[] fields,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashGetManyAsync(key, fields);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashGetAsync(key, fields, flags),
                new Context());
        }

        public Task<bool> HashDeleteAsync(RedisKey key, RedisValue field, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashDeleteAsync(key, field);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashDeleteAsync(key, field, flags),
                new Context());
        }

        public Task<long> HashDeleteAsync(RedisKey key, RedisValue[] fields, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashDeleteManyAsync(key, fields);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashDeleteAsync(key, fields, flags),
                new Context());
        }

        public bool HashDelete(RedisKey key, RedisValue field, CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            return HashDeleteAsync(key, field, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public Task<long> HashIncrementAsync(RedisKey key, RedisValue field, long value,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashIncrementAsync(key, field, value);
            }

            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashIncrementAsync(key, field, value, flags),
                new Context());
        }

        public Task<double> HashIncrementAsync(RedisKey key, RedisValue field, double value,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashIncrementAsync(key, field, value);
            }

            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashIncrementAsync(key, field, value, flags),
                new Context());
        }

        public Task<long> HashDecrementAsync(RedisKey key, RedisValue field, long value,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashDecrementAsync(key, field, value);
            }

            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashDecrementAsync(key, field, value, flags),
                new Context());
        }

        public Task<double> HashDecrementAsync(RedisKey key, RedisValue field, double value,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashDecrementAsync(key, field, value);
            }

            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashDecrementAsync(key, field, value, flags),
                new Context());
        }

        public Task<long> HashStringLengthAsync(RedisKey key, RedisValue field, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashStringLengthAsync(key, field);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashStringLengthAsync(key, field, flags),
                new Context());
        }

        public Task<long> HashLengthAsync(RedisKey key, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashLengthAsync(key);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashLengthAsync(key, flags),
                new Context());
        }

        public Task<bool> KeyFieldSetAsync(RedisKey key, RedisValue field, RedisValue value,
            When when = When.Always, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashSetAsync(key, field, value, when);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringSetAsync(FieldKey(key, field), value, null, when, flags),
                new Context());
        }

        public Task<RedisValue> KeyFieldGetAsync(RedisKey key, RedisValue field,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashGetAsync(key, field);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringGetAsync(FieldKey(key, field), flags),
                new Context());
        }

        public Task<RedisValue[]> KeyFieldGetAsync(RedisKey key, RedisValue[] fields,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashGetManyAsync(key, fields);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                {
                    var underlying = UnderlyingDatabase;

                    return Task.WhenAll(fields.Select(field =>
                        underlying.StringGetAsync(FieldKey(key, field), flags)));
                },
                new Context());
        }

        public Task<long> KeyFieldLengthAsync(RedisKey key, RedisValue field, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashStringLengthAsync(key, field);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringLengthAsync(FieldKey(key, field), flags),
                new Context());
        }

        public Task<long> KeyFieldDeleteAsync(RedisKey key, RedisValue[] fields,
            CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashDeleteManyAsync(key, fields);
            }

            return idempotentPolicy.ExecuteAsync(async _ =>
                {
                    var underlying = UnderlyingDatabase;

                    var deleted = await Task.WhenAll(fields.Select(field =>
                        underlying.KeyDeleteAsync(FieldKey(key, field), flags))).ConfigureAwait(false);

                    return deleted.LongCount(wasDeleted => wasDeleted);
                },
                new Context());
        }

        public IAsyncEnumerable<HashEntry> HashScanAsync(RedisKey key, RedisValue pattern = default,
            int pageSize = 250, long cursor = 0, int pageOffset = 0, CommandFlags flags = CommandFlags.None)
        {
            return hsetOffload
                ? PgHashScanAsync(key, pattern)
                : UnderlyingDatabase.HashScanAsync(key, pattern, pageSize, cursor, pageOffset, flags);
        }

        public IAsyncEnumerable<RedisKey> KeyScanAsync(RedisValue pattern, int pageSize = 250,
            CommandFlags flags = CommandFlags.None)
        {
            return hsetOffload ? PgKeyScanAsync(pattern) : RespKeyScanAsync(pattern, pageSize, flags);
        }

        public IEnumerable<HashEntry> HashScan(RedisKey key, RedisValue pattern = default,
            int pageSize = 250, long cursor = 0, int pageOffset = 0, CommandFlags flags = CommandFlags.None)
        {
            if (!hsetOffload)
            {
                return UnderlyingDatabase.HashScan(key, pattern, pageSize, cursor, pageOffset, flags);
            }

#pragma warning disable VSTHRD002
            return CollectAsync().GetAwaiter().GetResult();
#pragma warning restore VSTHRD002

            async Task<List<HashEntry>> CollectAsync()
            {
                var results = new List<HashEntry>();

                await foreach (var entry in PgHashScanAsync(key, pattern))
                {
                    results.Add(entry);
                }

                return results;
            }
        }

        public Task<bool> SetAddAsync(RedisKey key, RedisValue value, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SetAddAsync(key, value, flags),
                new Context());
        }

        public Task<bool> SetContainsAsync(RedisKey key, RedisValue value, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SetContainsAsync(key, value, flags),
                new Context());
        }

        public Task<bool> SetRemoveAsync(RedisKey key, RedisValue value, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SetRemoveAsync(key, value, flags),
                new Context());
        }

        public Task<long> SetRemoveAsync(RedisKey key, RedisValue[] values, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SetRemoveAsync(key, values, flags),
                new Context());
        }

        public Task<RedisValue[]> SetMembersAsync(RedisKey key, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SetMembersAsync(key, flags),
                new Context());
        }

        public Task<bool> SortedSetAddAsync(RedisKey key, RedisValue member, double score,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetAddAsync(key, member, score, flags),
                new Context());
        }

        public Task<long> SortedSetLengthAsync(RedisKey key, double min = double.NegativeInfinity,
            double max = double.PositiveInfinity, Exclude exclude = Exclude.None,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetLengthAsync(key, min, max, exclude, flags),
                new Context());
        }

        public Task<long> SortedSetRemoveRangeByScoreAsync(RedisKey key,
            double start = double.NegativeInfinity, double stop = double.PositiveInfinity,
            Exclude exclude = Exclude.None, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetRemoveRangeByScoreAsync(key, start, stop, exclude, flags),
                new Context());
        }

        public Task<bool> SortedSetUpdateAsync(RedisKey key, RedisValue member, double score,
            SortedSetWhen when = SortedSetWhen.Always, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetUpdateAsync(key, member, score, when, flags),
                new Context());
        }

        public Task<bool> SortedSetRemoveAsync(RedisKey key, RedisValue member, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetRemoveAsync(key, member, flags),
                new Context());
        }

        public Task<long> SortedSetRemoveAsync(RedisKey key, RedisValue[] members,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetRemoveAsync(key, members, flags),
                new Context());
        }

        public Task<SortedSetEntry[]> SortedSetRangeByRankWithScoresAsync(RedisKey key,
            long start = 0, long stop = -1, Order order = Order.Ascending,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetRangeByRankWithScoresAsync(key, start, stop, order, flags),
                new Context());
        }

        public Task<SortedSetEntry[]> SortedSetRangeByScoreWithScoresAsync(RedisKey key,
            double start = double.NegativeInfinity, double stop = double.PositiveInfinity,
            Exclude exclude = Exclude.None, Order order = Order.Ascending,
            long skip = 0, long take = -1, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.SortedSetRangeByScoreWithScoresAsync(key, start, stop, exclude, order, skip,
                        take, flags),
                new Context());
        }

        public Task<bool> StringSetAsync(RedisKey key, RedisValue value, TimeSpan? expiry = null,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringSetAsync(key, value, expiry, When.Always, flags),
                new Context());
        }

        public Task<bool> StringSetIfAbsentAsync(RedisKey key, RedisValue value, TimeSpan expiry,
            CommandFlags flags = CommandFlags.None)
        {
            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringSetAsync(key, value, expiry, When.NotExists, flags),
                new Context());
        }

        public bool StringSet(RedisKey key, RedisValue value, TimeSpan? expiry = null,
            CommandFlags flags = CommandFlags.None)
        {
#pragma warning disable VSTHRD002
            return StringSetAsync(key, value, expiry, flags).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public Task<RedisValue> StringGetAsync(RedisKey key, CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringGetAsync(key, flags),
                new Context());
        }

        public Task<RedisValue> StringGetSetAsync(RedisKey key, RedisValue value,
            CommandFlags flags = CommandFlags.None)
        {
            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.StringGetSetAsync(key, value, flags),
                new Context());
        }

        public Task<long> PublishAsync(RedisChannel channel, RedisValue message,
            CommandFlags flags = CommandFlags.None)
        {
            return nonIdempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.PublishAsync(channel, message, flags),
                new Context());
        }

        private async Task<ResilientNpgsqlConnection.ResilientNpgsqlConnection> OpenAsync(
            CancellationToken cancellationToken = default)
        {
            var conn = new ResilientNpgsqlConnection.ResilientNpgsqlConnection(connectionString(), log);
            await conn.OpenAsync(cancellationToken);

            return conn;
        }

        private Task<bool> KeyRenameAsync(RedisKey key, RedisKey newKey, When when = When.Always,
            CommandFlags flags = CommandFlags.None)
        {
            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.KeyRenameAsync(key, newKey, when, flags),
                new Context());
        }

        private Task HashSetAsync(RedisKey key, HashEntry[] hashFields, CommandFlags flags = CommandFlags.None)
        {
            if (hsetOffload)
            {
                return PgHashSetBatchAsync(key, hashFields);
            }

            return idempotentPolicy.ExecuteAsync(_ =>
                    UnderlyingDatabase.HashSetAsync(key, hashFields, flags),
                new Context());
        }

        private async Task<bool> PgHashSetAsync(RedisKey key, RedisValue field, RedisValue value, When when)
        {
            var sql = when == When.NotExists
                ? """
                  INSERT INTO "CacheSetHash"("Key","Field","ByteValue")
                  VALUES(@k,@f,@v)
                  ON CONFLICT("Key","Field")
                  DO UPDATE SET "ByteValue"=EXCLUDED."ByteValue","Deleted"=0
                  WHERE "CacheSetHash"."Deleted"=1
                  RETURNING true;
                  """
                : """
                  INSERT INTO "CacheSetHash"("Key","Field","ByteValue")
                  VALUES(@k,@f,@v)
                  ON CONFLICT("Key","Field")
                  DO UPDATE SET "ByteValue"=EXCLUDED."ByteValue","Deleted"=0
                  RETURNING true;
                  """;

            await using var conn = await OpenAsync();
            await using var cmd = new ResilientNpgsqlCommand(conn, sql);
            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());
            cmd.Parameters.AddWithValue("v", (byte[]?)value ?? []);

            return await cmd.ExecuteScalarAsync() is not null and not DBNull;
        }

        private async Task PgHashSetBatchAsync(RedisKey key, HashEntry[] hashFields)
        {
            if (hashFields.Length == 0)
            {
                return;
            }

            await using var conn = await OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            try
            {
                await using var cmd = new ResilientNpgsqlCommand(conn, """
                                                                       INSERT INTO "CacheSetHash"("Key","Field","ByteValue")
                                                                       VALUES(@k,@f,@v)
                                                                       ON CONFLICT("Key","Field")
                                                                       DO UPDATE SET "ByteValue"=EXCLUDED."ByteValue","Deleted"=0;
                                                                       """);

                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("k", key.ToString());
                cmd.Parameters.AddWithValue("f", "");
                cmd.Parameters.AddWithValue("v", Array.Empty<byte>());

                foreach (var e in hashFields)
                {
                    cmd.Parameters["k"].Value = key.ToString();
                    cmd.Parameters["f"].Value = e.Name.ToString();
                    cmd.Parameters["v"].Value = (byte[]?)e.Value ?? [];
                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        private async Task<RedisValue> PgHashGetAsync(RedisKey key, RedisValue field)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """SELECT "ByteValue","IntValue","FloatValue" FROM "CacheSetHash" WHERE "Key"=@k AND "Field"=@f AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return RedisValue.Null;
            }

            if (!await reader.IsDBNullAsync(0))
            {
                return (RedisValue)await reader.GetFieldValueAsync<byte[]>(0);
            }

            if (!await reader.IsDBNullAsync(1))
            {
                return (RedisValue)reader.GetInt64(1).ToString();
            }

            if (!await reader.IsDBNullAsync(2))
            {
                return (RedisValue)reader.GetDouble(2).ToString(CultureInfo.InvariantCulture);
            }

            return RedisValue.Null;
        }

        private async Task<RedisValue[]> PgHashGetManyAsync(RedisKey key, RedisValue[] fields)
        {
            var fs = fields.Select(f => f.ToString()).ToArray();
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """SELECT "Field","ByteValue","IntValue","FloatValue" FROM "CacheSetHash" WHERE "Key"=@k AND "Field"=ANY(@fields) AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());

            // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
            cmd.Parameters.Add(new NpgsqlParameter("fields", NpgsqlDbType.Array | NpgsqlDbType.Text)
            {
                Value = fs
            });

            var lookup = new Dictionary<string, RedisValue>();
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var f = reader.GetString(0);
                RedisValue value;

                if (!await reader.IsDBNullAsync(1))
                {
                    value = (RedisValue)await reader.GetFieldValueAsync<byte[]>(1);
                }
                else if (!await reader.IsDBNullAsync(2))
                {
                    value = (RedisValue)reader.GetInt64(2).ToString();
                }
                else if (!await reader.IsDBNullAsync(3))
                {
                    value = (RedisValue)reader.GetDouble(3).ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    value = RedisValue.Null;
                }

                lookup[f] = value;
            }

            return [.. fs.Select(f => lookup.TryGetValue(f, out var v) ? v : RedisValue.Null)];
        }

        private async Task<long> PgHashLengthAsync(RedisKey key)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """SELECT count(*) FROM "CacheSetHash" WHERE "Key"=@k AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());

            return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
        }

        private async Task<bool> PgHashDeleteAsync(RedisKey key, RedisValue field)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """UPDATE "CacheSetHash" SET "Deleted"=1,"ByteValue"=NULL,"IntValue"=NULL,"FloatValue"=NULL WHERE "Key"=@k AND "Field"=@f AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        private async Task<long> PgHashDeleteManyAsync(RedisKey key, RedisValue[] fields)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """UPDATE "CacheSetHash" SET "Deleted"=1,"ByteValue"=NULL,"IntValue"=NULL,"FloatValue"=NULL WHERE "Key"=@k AND "Field"=ANY(@fields) AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());

            // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
            cmd.Parameters.Add(new NpgsqlParameter("fields", NpgsqlDbType.Array | NpgsqlDbType.Text)
            {
                Value = fields.Select(f => f.ToString()).ToArray()
            });

            return await cmd.ExecuteNonQueryAsync();
        }

        private async Task<long> PgHashIncrementAsync(RedisKey key, RedisValue field, long value)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn, """
                                                                   INSERT INTO "CacheSetHash"("Key","Field","IntValue")
                                                                   VALUES(@k,@f,@v)
                                                                   ON CONFLICT("Key","Field")
                                                                   DO UPDATE SET "IntValue"=COALESCE("CacheSetHash"."IntValue",0)+@v,"Deleted"=0
                                                                   RETURNING "IntValue";
                                                                   """);

            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());
            cmd.Parameters.AddWithValue("v", value);

            return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
        }

        private async Task<double> PgHashIncrementAsync(RedisKey key, RedisValue field, double value)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn, """
                                                                   INSERT INTO "CacheSetHash"("Key","Field","FloatValue")
                                                                   VALUES(@k,@f,@v)
                                                                   ON CONFLICT("Key","Field")
                                                                   DO UPDATE SET "FloatValue"=COALESCE("CacheSetHash"."FloatValue",0)+@v,"Deleted"=0
                                                                   RETURNING "FloatValue";
                                                                   """);

            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());
            cmd.Parameters.AddWithValue("v", value);

            return (double)(await cmd.ExecuteScalarAsync() ?? 0d);
        }

        private Task<long> PgHashDecrementAsync(RedisKey key, RedisValue field, long value)
        {
            return PgHashIncrementAsync(key, field, -value);
        }

        private Task<double> PgHashDecrementAsync(RedisKey key, RedisValue field, double value)
        {
            return PgHashIncrementAsync(key, field, -value);
        }

        private async Task<long> PgHashStringLengthAsync(RedisKey key, RedisValue field)
        {
            await using var conn = await OpenAsync();

            await using var cmd = new ResilientNpgsqlCommand(conn,
                """SELECT length("ByteValue"), length("IntValue"::text), length("FloatValue"::text) FROM "CacheSetHash" WHERE "Key"=@k AND "Field"=@f AND "Deleted"=0;""");

            cmd.Parameters.AddWithValue("k", key.ToString());
            cmd.Parameters.AddWithValue("f", field.ToString());
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return 0L;
            }

            if (!await reader.IsDBNullAsync(0))
            {
                return Convert.ToInt64(reader.GetValue(0));
            }

            if (!await reader.IsDBNullAsync(1))
            {
                return Convert.ToInt64(reader.GetValue(1));
            }

            if (!await reader.IsDBNullAsync(2))
            {
                return Convert.ToInt64(reader.GetValue(2));
            }

            return 0L;
        }

        private async IAsyncEnumerable<HashEntry> PgHashScanAsync(RedisKey key, RedisValue pattern,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            var like = GlobToLike(pattern);

            var sql = like is null
                ? """SELECT "Field","ByteValue","IntValue","FloatValue" FROM "CacheSetHash" WHERE "Key"=@k AND "Deleted"=0 ORDER BY "Field";"""
                : """SELECT "Field","ByteValue","IntValue","FloatValue" FROM "CacheSetHash" WHERE "Key"=@k AND "Deleted"=0 AND "Field" LIKE @p ORDER BY "Field";""";

            await using var conn = await OpenAsync(token);
            await using var cmd = new ResilientNpgsqlCommand(conn, sql);
            cmd.Parameters.AddWithValue("k", key.ToString());

            if (like is not null)
            {
                cmd.Parameters.AddWithValue("p", like);
            }

            await using var reader = await cmd.ExecuteReaderAsync(token);

            while (await reader.ReadAsync(token))
            {
                var field = reader.GetString(0);
                RedisValue value;

                if (!await reader.IsDBNullAsync(1, token))
                {
                    value = (RedisValue)await reader.GetFieldValueAsync<byte[]>(1, token);
                }
                else if (!await reader.IsDBNullAsync(2, token))
                {
                    value = (RedisValue)reader.GetInt64(2).ToString();
                }
                else if (!await reader.IsDBNullAsync(3, token))
                {
                    value = (RedisValue)reader.GetDouble(3).ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    value = RedisValue.Null;
                }

                yield return new HashEntry(field, value);
            }
        }

        private async IAsyncEnumerable<RedisKey> RespKeyScanAsync(RedisValue pattern, int pageSize,
            CommandFlags flags, [EnumeratorCancellation] CancellationToken token = default)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);

            var scanDatabase = UnderlyingDatabase;

            foreach (var server in scanDatabase.Multiplexer.GetServers())
            {
                if (!server.IsConnected || server.IsReplica)
                {
                    continue;
                }

                await foreach (var key in server.KeysAsync(scanDatabase.Database, pattern, pageSize,
                                   flags: flags).WithCancellation(token))
                {
                    if (seen.Add(key.ToString()))
                    {
                        yield return key;
                    }
                }
            }
        }

        private async IAsyncEnumerable<RedisKey> PgKeyScanAsync(RedisValue pattern,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            var like = GlobToLike(pattern);

            var sql = like is null
                ? """SELECT DISTINCT "Key" FROM "CacheSetHash" WHERE "Deleted"=0 ORDER BY "Key";"""
                : """SELECT DISTINCT "Key" FROM "CacheSetHash" WHERE "Deleted"=0 AND "Key" LIKE @p ORDER BY "Key";""";

            await using var conn = await OpenAsync(token);
            await using var cmd = new ResilientNpgsqlCommand(conn, sql);

            if (like is not null)
            {
                cmd.Parameters.AddWithValue("p", like);
            }

            await using var reader = await cmd.ExecuteReaderAsync(token);

            while (await reader.ReadAsync(token))
            {
                yield return reader.GetString(0);
            }
        }

        private static string? GlobToLike(RedisValue pattern)
        {
            var p = pattern.ToString();

            if (string.IsNullOrEmpty(p) || p == "*")
            {
                return null;
            }

            return p
                .Replace(@"\", @"\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_")
                .Replace("*", "%")
                .Replace("?", "_");
        }
    }
}