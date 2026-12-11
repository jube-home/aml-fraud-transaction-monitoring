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

using Jube.Cache.Orchestrator.Models;

namespace Jube.Cache.Orchestrator.Interfaces
{
    public interface IEtcdGateway : IDisposable
    {
        Task<long> GrantLeaseAsync(int timeToLiveSeconds, CancellationToken token);

        Task<bool> KeepAliveAsync(long leaseId, CancellationToken token);

        Task RevokeLeaseAsync(long leaseId, CancellationToken token);

        Task<EtcdRangeResult> RangePrefixAsync(string prefix, CancellationToken token);

        Task<EtcdTransactionResult> TransactAsync(IReadOnlyList<EtcdCompare> compares,
            IReadOnlyList<EtcdOperation> onSuccess, IReadOnlyList<EtcdOperation> onFailure, CancellationToken token);

        IAsyncEnumerable<EtcdWatchEvent> WatchPrefixAsync(string prefix, long startRevision, CancellationToken token);

        Task<IReadOnlyList<string>> HealthyMembersAsync(CancellationToken token);
    }
}
