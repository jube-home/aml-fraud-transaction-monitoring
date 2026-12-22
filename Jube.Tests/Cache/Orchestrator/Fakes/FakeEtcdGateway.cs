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
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeEtcdGateway(FakeRespOrchestratorClock clock) : IEtcdGateway
    {
        private readonly Lock gate = new();
        private readonly List<EtcdWatchEvent> history = [];
        private readonly SortedDictionary<string, EtcdKeyValue> keys = new(StringComparer.Ordinal);
        private readonly Dictionary<long, (long Ttl, long ExpiresAt)> leases = new();
        private readonly List<(string Prefix, Channel<EtcdWatchEvent> Channel)> watches = [];
        private long nextLeaseId = 100;
        private long revision = 1;

        public bool Unavailable { get; set; }

        public IReadOnlyList<string> Members { get; set; } = ["etcd1:2379", "etcd2:2379", "etcd3:2379"];

        public Task<long> GrantLeaseAsync(int timeToLiveSeconds, CancellationToken token)
        {
            lock (gate)
            {
                Enter("lease grant", token);
                var id = ++nextLeaseId;
                var ttl = Math.Max(2, timeToLiveSeconds) * 1000L;
                leases[id] = (ttl, clock.MonotonicMilliseconds + ttl);

                return Task.FromResult(id);
            }
        }

        public Task<bool> KeepAliveAsync(long leaseId, CancellationToken token)
        {
            lock (gate)
            {
                Enter("lease keepalive", token);

                if (!leases.TryGetValue(leaseId, out var lease))
                {
                    return Task.FromResult(false);
                }

                leases[leaseId] = (lease.Ttl, clock.MonotonicMilliseconds + lease.Ttl);

                return Task.FromResult(true);
            }
        }

        public Task RevokeLeaseAsync(long leaseId, CancellationToken token)
        {
            lock (gate)
            {
                Enter("lease revoke", token);

                if (!leases.Remove(leaseId))
                {
                    throw new EtcdUnavailableException("lease revoke");
                }

                DeleteLeaseKeys(leaseId);

                return Task.CompletedTask;
            }
        }

        public Task<EtcdRangeResult> RangePrefixAsync(string prefix, CancellationToken token)
        {
            lock (gate)
            {
                Enter("range", token);

                return Task.FromResult(new EtcdRangeResult(revision,
                    [.. keys.Values.Where(item => item.Key.StartsWith(prefix, StringComparison.Ordinal))]));
            }
        }

        public Task<EtcdTransactionResult> TransactAsync(IReadOnlyList<EtcdCompare> compares,
            IReadOnlyList<EtcdOperation> onSuccess, IReadOnlyList<EtcdOperation> onFailure, CancellationToken token)
        {
            lock (gate)
            {
                Enter("transaction", token);

                var succeeded = compares.All(Holds);
                var operations = succeeded ? onSuccess : onFailure;

                if (operations.Any(item => item.LeaseId.HasValue && !leases.ContainsKey(item.LeaseId.Value)))
                {
                    throw new EtcdUnavailableException("transaction");
                }

                var next = revision + 1;
                var changed = false;
                var read = new List<EtcdKeyValue>();

                foreach (var operation in operations)
                {
                    switch (operation.Kind)
                    {
                        case EtcdOperationKind.Put:
                            var created = keys.TryGetValue(operation.Key, out var existing)
                                ? existing.CreateRevision
                                : next;
                            var written = new EtcdKeyValue(operation.Key, operation.Value, created, next,
                                operation.LeaseId ?? 0);
                            keys[operation.Key] = written;
                            Emit(new EtcdWatchEvent(EtcdWatchEventType.Put, written, next));
                            changed = true;

                            break;
                        case EtcdOperationKind.Delete:
                            if (keys.Remove(operation.Key))
                            {
                                Emit(Deletion(operation.Key, next));
                                changed = true;
                            }

                            break;
                        case EtcdOperationKind.Range:
                        default:
                            if (keys.TryGetValue(operation.Key, out var found))
                            {
                                read.Add(found);
                            }

                            break;
                    }
                }

                if (changed)
                {
                    revision = next;
                }

                return Task.FromResult(new EtcdTransactionResult(succeeded, revision, read));
            }
        }

        public async IAsyncEnumerable<EtcdWatchEvent> WatchPrefixAsync(string prefix, long startRevision,
            [EnumeratorCancellation] CancellationToken token)
        {
            var channel = Channel.CreateUnbounded<EtcdWatchEvent>();

            lock (gate)
            {
                Enter("watch", token);

                if (startRevision > 0)
                {
                    foreach (var past in history.Where(item => item.Revision >= startRevision
                                                               && item.KeyValue.Key.StartsWith(prefix,
                                                                   StringComparison.Ordinal)))
                    {
                        channel.Writer.TryWrite(past);
                    }
                }

                watches.Add((prefix, channel));
            }

            await foreach (var item in channel.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                yield return item;
            }
        }

        public Task<IReadOnlyList<string>> HealthyMembersAsync(CancellationToken token)
        {
            return Task.FromResult(Unavailable ? [] : Members);
        }

        public void Dispose()
        {
        }

        public EtcdKeyValue? Find(string key)
        {
            lock (gate)
            {
                ExpireLeases();

                return keys.GetValueOrDefault(key);
            }
        }

        public void PutRaw(string key, string value, long leaseId = 0)
        {
            lock (gate)
            {
                revision++;
                var written = new EtcdKeyValue(key, value, revision, revision, leaseId);
                keys[key] = written;
                Emit(new EtcdWatchEvent(EtcdWatchEventType.Put, written, revision));
            }
        }

        public void ExpireLeases()
        {
            lock (gate)
            {
                foreach (var expired in leases.Where(item => clock.MonotonicMilliseconds >= item.Value.ExpiresAt)
                             .Select(item => item.Key).ToList())
                {
                    leases.Remove(expired);
                    DeleteLeaseKeys(expired);
                }
            }
        }

        public void EndWatches()
        {
            lock (gate)
            {
                foreach (var watch in watches)
                {
                    watch.Channel.Writer.TryComplete();
                }

                watches.Clear();
            }
        }

        private void Enter(string operation, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (Unavailable)
            {
                throw new EtcdUnavailableException(operation);
            }

            ExpireLeases();
        }

        private bool Holds(EtcdCompare compare)
        {
            var found = keys.GetValueOrDefault(compare.Key);
            var actual = compare.Target == EtcdCompareTarget.Create
                ? found?.CreateRevision ?? 0
                : found?.ModRevision ?? 0;

            return actual == compare.Revision;
        }

        private void DeleteLeaseKeys(long leaseId)
        {
            var attached = keys.Values.Where(item => item.LeaseId == leaseId).Select(item => item.Key).ToList();

            if (attached.Count == 0)
            {
                return;
            }

            revision++;

            foreach (var key in attached)
            {
                keys.Remove(key);
                Emit(Deletion(key, revision));
            }
        }

        private void Emit(EtcdWatchEvent item)
        {
            history.Add(item);

            foreach (var watch in watches.Where(watch =>
                         item.KeyValue.Key.StartsWith(watch.Prefix, StringComparison.Ordinal)))
            {
                watch.Channel.Writer.TryWrite(item);
            }
        }

        private static EtcdWatchEvent Deletion(string key, long at)
        {
            return new EtcdWatchEvent(EtcdWatchEventType.Delete, new EtcdKeyValue(key, string.Empty, 0, at, 0), at);
        }
    }
}