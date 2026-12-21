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
using Jube.Service.CacheTtlCounterEntryRemovalBatch;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCacheTtlCounterEntryRemovalBatch(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "CacheTtlCounterEntryRemovalBatchList", OperationKind.Read, true, false,
                    "Lists TTL counter entry removal batches -- each row is one pass of the TTL counter administration "
                    + "that removed expired hash-set entries of a TTL counter from the cache -- most recent first, with the "
                    + "counter, its model, the reference date the pass used, how many hash-set entries it removed and the "
                    + "oldest and newest reference date among them, when it finished and how long it took. Child entry and "
                    + "response-time detail is not shown. Not scoped to any tenant. Supports optional date-range and search "
                    + "filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased random "
                    + "subset of matching rows instead of the most recent ones.",
                    CacheTtlCounterEntryRemovalBatchService.RequiredPermissions,
                    CacheTtlCounterEntryRemovalBatchService.RequiresLandlord));
        }
    }
}