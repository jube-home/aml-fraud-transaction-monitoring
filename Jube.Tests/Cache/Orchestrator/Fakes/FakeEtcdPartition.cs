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
using System.Threading;
using System.Threading.Tasks;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeEtcdPartition(FakeEtcdGateway etcd, FakeRespOrchestratorClock clock) : IEtcdGateway
    {
        public bool Partitioned { get; set; }

        public bool LoseReplies { get; set; }

        public bool LoseNextStateWriteReply { get; set; }

        public long DelayNextStateWriteReplyMilliseconds { get; set; }

        public long RequestDelayMilliseconds { get; set; }

        public long ReplyDelayMilliseconds { get; set; }

        public Task<long> GrantLeaseAsync(int timeToLiveSeconds, CancellationToken token)
        {
            return CallAsync("lease grant", () => etcd.GrantLeaseAsync(timeToLiveSeconds, token));
        }

        public Task<bool> KeepAliveAsync(long leaseId, CancellationToken token)
        {
            return CallAsync("lease keepalive", () => etcd.KeepAliveAsync(leaseId, token));
        }

        public Task RevokeLeaseAsync(long leaseId, CancellationToken token)
        {
            return CallAsync("lease revoke", async () =>
            {
                await etcd.RevokeLeaseAsync(leaseId, token).ConfigureAwait(false);

                return true;
            });
        }

        public Task<EtcdRangeResult> RangePrefixAsync(string prefix, CancellationToken token)
        {
            return CallAsync("range", () => etcd.RangePrefixAsync(prefix, token));
        }

        public Task<EtcdTransactionResult> TransactAsync(IReadOnlyList<EtcdCompare> compares,
            IReadOnlyList<EtcdOperation> onSuccess, IReadOnlyList<EtcdOperation> onFailure, CancellationToken token)
        {
            return CallAsync("transaction", async () =>
            {
                var result = await etcd.TransactAsync(compares, onSuccess, onFailure, token).ConfigureAwait(false);

                if (!compares.Any(compare => compare.Key.EndsWith("/state", StringComparison.Ordinal)))
                {
                    return result;
                }

                clock.Advance(DelayNextStateWriteReplyMilliseconds);
                DelayNextStateWriteReplyMilliseconds = 0;

                if (!LoseNextStateWriteReply)
                {
                    return result;
                }

                LoseNextStateWriteReply = false;

                throw new EtcdUnavailableException("transaction");
            });
        }

        public IAsyncEnumerable<EtcdWatchEvent> WatchPrefixAsync(string prefix, long startRevision,
            CancellationToken token)
        {
            return Partitioned
                ? throw new EtcdUnavailableException("watch")
                : etcd.WatchPrefixAsync(prefix, startRevision, token);
        }

        public Task<IReadOnlyList<string>> HealthyMembersAsync(CancellationToken token)
        {
            return Partitioned
                ? Task.FromResult<IReadOnlyList<string>>([])
                : etcd.HealthyMembersAsync(token);
        }

        public void Dispose()
        {
        }

        private async Task<T> CallAsync<T>(string operation, Func<Task<T>> call)
        {
            if (Partitioned)
            {
                throw new EtcdUnavailableException(operation);
            }

            clock.Advance(RequestDelayMilliseconds);
            var result = await call().ConfigureAwait(false);
            clock.Advance(ReplyDelayMilliseconds);

            return LoseReplies ? throw new EtcdUnavailableException(operation) : result;
        }
    }
}
