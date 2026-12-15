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

using System.Collections.Concurrent;
using Jube.RespMessageQueue.Exceptions;
using Jube.RespMessageQueue.Models;
using MessagePack;
using StackExchange.Redis;

namespace Jube.RespMessageQueue
{
    public sealed class RespMessageQueue<T>
    {
        private readonly RespMessageQueueConnection connection;
        private readonly ConcurrentDictionary<string, long> lengths = new(StringComparer.Ordinal);
        private readonly Func<IReadOnlyList<RespMessageQueueOwner>> owners;
        private int next = -1;

        public RespMessageQueue(RespMessageQueueName name, RespMessageQueueConnection connection,
            Func<IReadOnlyList<RespMessageQueueOwner>> owners)
        {
            Name = name;
            this.connection = connection ?? throw new ArgumentNullException(nameof(connection));
            this.owners = owners ?? throw new ArgumentNullException(nameof(owners));
        }

        public RespMessageQueueName Name { get; }

        public async Task EnqueueAsync(RespMessageQueueOwner owner, T item, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var listKey = RespMessageQueueKeys.List(owner, Name);

            try
            {
                var body = MessagePackSerializer.Serialize(item, connection.Options.SerializerOptions,
                    CancellationToken.None);
                var database = connection.Database;

                await ThrowIfFullAsync(database, listKey).ConfigureAwait(false);

                var messageId = Guid.NewGuid().ToString("N");
                var transaction = database.CreateTransaction();
                var set = transaction.StringSetAsync(RespMessageQueueKeys.Body(listKey, messageId), body);
                var push = transaction.ListRightPushAsync(listKey, messageId);

                if (!await transaction.ExecuteAsync().ConfigureAwait(false))
                {
                    throw new RespMessageQueueException($"The enqueue to {listKey} was not executed.");
                }

                await set.ConfigureAwait(false);
                lengths[listKey] = await push.ConfigureAwait(false);
                connection.Counters.Enqueued(owner, Name, 1);
            }
            catch (Exception ex) when (ex is not RespMessageQueueException and not OperationCanceledException)
            {
                throw new RespMessageQueueException($"The enqueue to {listKey} failed ({ex.GetType().Name}).", ex);
            }
        }

        public async Task<RespMessageQueueBatch<T>> DequeueAsync(int maximum, CancellationToken token,
            Func<CancellationToken, ValueTask>? beforeLook = null, Func<RespMessageQueueOwner, bool>? isDue = null)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(maximum, 1);

            while (true)
            {
                token.ThrowIfCancellationRequested();

                if (beforeLook != null)
                {
                    await beforeLook(token).ConfigureAwait(false);
                }

                var current = isDue == null ? owners() : [.. owners().Where(isDue)];

                if (current.Count > 0)
                {
                    var database = connection.Database;
                    var start = (int)((uint)Interlocked.Increment(ref next) % (uint)current.Count);
                    var counts = await Task.WhenAll(current.Select(owner =>
                        database.ListLengthAsync(RespMessageQueueKeys.List(owner, Name)))).ConfigureAwait(false);

                    for (var offset = 0; offset < current.Count; offset++)
                    {
                        var index = (start + offset) % current.Count;

                        if (counts[index] == 0)
                        {
                            continue;
                        }

                        var batch = await TryDequeueAsync(current[index], maximum, token).ConfigureAwait(false);

                        if (!batch.IsEmpty)
                        {
                            return batch;
                        }
                    }
                }

                await Task.Delay(connection.Options.IdleDelay, token).ConfigureAwait(false);
            }
        }

        public async Task<RespMessageQueueBatch<T>> TryDequeueAsync(RespMessageQueueOwner owner, int maximum,
            CancellationToken token)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(maximum, 1);
            token.ThrowIfCancellationRequested();

            await connection.EnsureAliveAsync().ConfigureAwait(false);

            var database = connection.Database;
            var listKey = RespMessageQueueKeys.List(owner, Name);
            var processingKey = RespMessageQueueKeys.Processing(listKey, connection.ConsumerId, Guid.NewGuid());

            try
            {
                await database.SetAddAsync(RespMessageQueueKeys.ProcessingSet, processingKey).ConfigureAwait(false);

                var moves = Enumerable.Range(0, maximum)
                    .Select(_ => database.ListMoveAsync(listKey, processingKey, ListSide.Left, ListSide.Right))
                    .ToArray();

                var ids = (await Task.WhenAll(moves).ConfigureAwait(false))
                    .Where(w => !w.IsNull).Select(s => s.ToString()).ToArray();

                if (ids.Length == 0)
                {
                    await database.SetRemoveAsync(RespMessageQueueKeys.ProcessingSet, processingKey)
                        .ConfigureAwait(false);

                    return Empty(owner, processingKey);
                }

                var values = await database.StringGetAsync([
                    .. ids
                        .Select(id => (RedisKey)RespMessageQueueKeys.Body(listKey, id))
                ]).ConfigureAwait(false);

                var items = new List<T>(ids.Length);
                var bodies = new List<byte[]>(ids.Length);
                var unreadable = new List<byte[]>();

                for (var i = 0; i < ids.Length; i++)
                {
                    if (values[i].IsNull)
                    {
                        connection.Log.Error(
                            $"RESP message queue: message {ids[i]} of {listKey} has no body and is left out.");

                        continue;
                    }

                    byte[] body = values[i]!;
                    bodies.Add(body);

                    try
                    {
                        items.Add(MessagePackSerializer.Deserialize<T>(body, connection.Options.SerializerOptions,
                            CancellationToken.None));
                    }
                    catch (MessagePackSerializationException ex)
                    {
                        connection.Log.Error(
                            $"RESP message queue: message {ids[i]} of {listKey} could not be read ({ex.GetType().Name}).");
                        unreadable.Add(body);
                    }
                }

                return new RespMessageQueueBatch<T>(owner, processingKey, items, ids, bodies, unreadable);
            }
            catch
            {
                connection.Abandon(processingKey, listKey);

                throw;
            }
        }

        public async Task AckAsync(RespMessageQueueBatch<T> batch, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (batch.IsEmpty)
            {
                return;
            }

            var listKey = RespMessageQueueKeys.List(batch.Owner, Name);
            var database = connection.Database;
            var transaction = database.CreateTransaction();
            var bodies = transaction.KeyDeleteAsync([
                .. batch.Ids
                    .Select(id => (RedisKey)RespMessageQueueKeys.Body(listKey, id))
            ]);
            var processing = transaction.KeyDeleteAsync(batch.ProcessingKey);

            if (!await transaction.ExecuteAsync().ConfigureAwait(false))
            {
                throw new RespMessageQueueException($"The acknowledgement of {batch.ProcessingKey} was not executed.");
            }

            await bodies.ConfigureAwait(false);
            await processing.ConfigureAwait(false);
            await database.SetRemoveAsync(RespMessageQueueKeys.ProcessingSet, batch.ProcessingKey)
                .ConfigureAwait(false);

            connection.Counters.Processed(batch.Owner, Name, batch.Ids.Count);
        }

        public async Task NackAsync(RespMessageQueueBatch<T> batch, bool requeue, CancellationToken token)
        {
            if (!requeue)
            {
                await AckAsync(batch, token).ConfigureAwait(false);

                return;
            }

            token.ThrowIfCancellationRequested();

            if (batch.IsEmpty)
            {
                return;
            }

            var listKey = RespMessageQueueKeys.List(batch.Owner, Name);
            var database = connection.Database;

            await Task.WhenAll(batch.Ids.Select(_ =>
                    database.ListMoveAsync(batch.ProcessingKey, listKey, ListSide.Right, ListSide.Left)))
                .ConfigureAwait(false);

            await database.SetRemoveAsync(RespMessageQueueKeys.ProcessingSet, batch.ProcessingKey)
                .ConfigureAwait(false);

            connection.Counters.Requeued(batch.Owner, Name, batch.Ids.Count);
        }

        public async Task<long> CountAsync(RespMessageQueueOwner owner, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var listKey = RespMessageQueueKeys.List(owner, Name);

            try
            {
                return await connection.Database.ListLengthAsync(listKey).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new RespMessageQueueException($"The count of {listKey} failed ({ex.GetType().Name}).", ex);
            }
        }

        public async Task<bool> HasPendingAsync(RespMessageQueueOwner owner, CancellationToken token)
        {
            if (await CountAsync(owner, token).ConfigureAwait(false) > 0)
            {
                return true;
            }

            var listKey = RespMessageQueueKeys.List(owner, Name);

            try
            {
                var database = connection.Database;

                foreach (var member in await database.SetMembersAsync(RespMessageQueueKeys.ProcessingSet)
                             .ConfigureAwait(false))
                {
                    if (RespMessageQueueKeys.TryParseProcessing(member.ToString(), out var source, out _)
                        && source == listKey
                        && await database.ListLengthAsync(member.ToString()).ConfigureAwait(false) > 0)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new RespMessageQueueException($"The pending check of {listKey} failed ({ex.GetType().Name}).",
                    ex);
            }

            return await CountAsync(owner, token).ConfigureAwait(false) > 0;
        }

        private static RespMessageQueueBatch<T> Empty(RespMessageQueueOwner owner, string processingKey)
        {
            return new RespMessageQueueBatch<T>(owner, processingKey, [], [], [], []);
        }

        private async Task ThrowIfFullAsync(IDatabase database, string listKey)
        {
            var maximum = connection.Options.MaximumLength;

            if (lengths.TryGetValue(listKey, out var known) && known < maximum)
            {
                return;
            }

            var length = await database.ListLengthAsync(listKey).ConfigureAwait(false);
            lengths[listKey] = length;

            if (length >= maximum)
            {
                throw new RespMessageQueueFullException($"The queue {listKey} is at its maximum length of {maximum}.");
            }
        }
    }
}