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
using Jube.Service.LocalCacheInstanceKey;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddLocalCacheInstanceKey(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "LocalCacheInstanceKeyList", OperationKind.Read, true, false,
                    "Lists per-key local (in-process) cache counters -- one row per cache key per node per flush with the "
                    + "requests and misses the node's local cache saw for that key, the time spent unpacking cached values, "
                    + "hash-set subscription and removal events and dual misses (missed locally and remotely) -- most "
                    + "recent first. The cache key is the structural key (for example Payload:<model id>:<identifier>), not "
                    + "transaction data. Not scoped to any tenant. Supports optional date-range and search filters, not "
                    + "scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased random subset of "
                    + "matching rows instead of the most recent ones.",
                    LocalCacheInstanceKeyService.RequiredPermissions,
                    LocalCacheInstanceKeyService.RequiresLandlord));
        }
    }
}