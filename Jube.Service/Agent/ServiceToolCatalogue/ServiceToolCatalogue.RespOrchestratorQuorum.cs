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

using Jube.Service.Agent.Models;
using Jube.Service.RespOrchestratorQuorum;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddRespOrchestratorQuorum(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "RespOrchestratorQuorumList", OperationKind.Read, true, false,
                    "Lists RESP orchestrator quorum samples, one row per instance per sample: etcd reachability and " +
                    "quorum, observer roster and quorum, whether the primary was reachable, replica attachment, " +
                    "redundancy and largest replica lag, and the worst quorum state. Filter by quorumStateId (1 " +
                    "Healthy, 2 Degraded, 3 Lost), redundancyId or modeId; defaults to the last hour. Use it to see " +
                    "whether a RESP failover is possible now and why quorum was lost.",
                    RespOrchestratorQuorumService.RequiredPermissions,
                    RespOrchestratorQuorumService.RequiresLandlord));
        }
    }
}