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
using Jube.Service.RespOrchestratorStatus;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddRespOrchestratorStatus(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "RespOrchestratorStatusList", OperationKind.Read, true, false,
                    "Lists RESP orchestrator node status samples written by the leader: role (1 Primary, 2 Replica, " +
                    "3 Unassigned, 4 Unreachable), reachability, generation, replication offset, lag in bytes and " +
                    "primary link per node. Filter by roleId; defaults to the last hour. Use it to see which node is " +
                    "primary and which replica is lagging.", RespOrchestratorStatusService.RequiredPermissions,
                    RespOrchestratorStatusService.RequiresLandlord));
        }
    }
}
