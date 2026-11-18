/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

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
using Jube.Service.RespSentinelStatus;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddRespSentinelStatus(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "RespSentinelStatusList", OperationKind.Read, true, false,
                    "Lists per-minute RESP Sentinel topology snapshots (SENTINEL MASTERS/SLAVES/SENTINELS), " +
                    "one row per master/slave/sentinel entity, most recent first, capped at 100000. Slave " +
                    "rows carry ReplicationLagSeconds (seconds since last ACK, read from the master's own " +
                    "INFO reply since Sentinel itself has no lag figure). Supports optional date-range and " +
                    "substring search (EntityType/Name/Ip/Flags/MasterLinkStatus) filters. Only populated " +
                    "when Sentinel is actually in use, not scoped to any tenant. Also accepts " +
                    "samplePercentage (0-100) to draw an unbiased random subset of matching rows instead of " +
                    "the most recent ones.", RespSentinelStatusService.RequiredPermissions,
                    RespSentinelStatusService.RequiresLandlord));
        }
    }
}