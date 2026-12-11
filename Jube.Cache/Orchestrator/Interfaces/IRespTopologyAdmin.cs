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
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator.Interfaces
{
    public interface IRespTopologyAdmin : IDisposable
    {
        RespOrchestratorTopologyKind Kind { get; }

        Task<RespNodeObservation> ObserveAsync(RespNodeEndpoint endpoint, CancellationToken token);

        Task FormAsync(RespNodeEndpoint primary, CancellationToken token);

        Task PromoteAsync(RespNodeEndpoint candidate, CancellationToken token);

        Task AbortPromotionAsync(RespNodeEndpoint target, CancellationToken token);

        Task AttachReplicaAsync(RespNodeEndpoint replica, RespNodeEndpoint primary, string primaryNodeKey,
            CancellationToken token);

        Task MeetAsync(RespNodeEndpoint primary, RespNodeEndpoint node, CancellationToken token);

        Task ForgetAsync(RespNodeEndpoint on, string nodeKey, CancellationToken token);

        Task RestoreOwnershipAsync(RespNodeEndpoint primary, CancellationToken token);

        Task HardenGenerationAsync(RespNodeEndpoint primary, CancellationToken token);

        Task DemoteAsync(RespNodeEndpoint stalePrimary, RespNodeEndpoint primary, CancellationToken token);

        Task<bool> DetectExternalManagerAsync(RespNodeEndpoint endpoint, CancellationToken token);
    }
}
