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
using Jube.Service.LocalCacheInstanceLru;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddLocalCacheInstanceLru(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "LocalCacheInstanceLruList", OperationKind.Read, true, false,
                    "Lists local (in-process) cache LRU counters -- one row per node per flush with the size and entry "
                    + "count of the node's local cache and the reads, adds, removals, least-recently-used evictions and "
                    + "updates since the previous flush, in bytes and in entries -- most recent first. Steady evictions "
                    + "mean the local cache is too small for the working set. Not scoped to any tenant. Supports optional "
                    + "date-range and search filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to "
                    + "draw an unbiased random subset of matching rows instead of the most recent ones.",
                    LocalCacheInstanceLruService.RequiredPermissions,
                    LocalCacheInstanceLruService.RequiresLandlord));
        }
    }
}