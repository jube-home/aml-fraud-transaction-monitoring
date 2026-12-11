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
    public interface IRespOrchestratorStore
    {
        Task<RespOrchestratorSnapshot> ReadAsync(CancellationToken token);

        Task<RespLeaderRecord> TryAcquireLeaderAsync(string instance, long leaseId, DateTime acquiredUtc,
            CancellationToken token);

        Task<long?> TryWriteStateAsync(long expectedModRevision, long? termOrNull, RespOrchestratorState state,
            CancellationToken token);

        Task PublishObservationAsync(string instance, long leaseId, RespObserverReport report, CancellationToken token);

        Task MarkDepartedAsync(string instance, DateTime departedUtc, CancellationToken token);

        Task ClearDepartedAsync(string instance, CancellationToken token);
        Task ReleaseAsync(string instance, long leaseId, long? term, CancellationToken token);

        IAsyncEnumerable<EtcdWatchEvent> WatchAsync(long startRevision, CancellationToken token);
    }
}
