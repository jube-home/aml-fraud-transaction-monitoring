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
using Jube.Service.CachePayloadLatestRemovalBatch;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCachePayloadLatestRemovalBatch(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "CachePayloadLatestRemovalBatchList", OperationKind.Read, true, false,
                    "Lists Redis latest-payload cache removal batches -- each row is one pruning pass that removed "
                    + "expired entries from a model's latest-count sorted set -- most recent first, with the model, the "
                    + "latest-count key, the reference date the pass used, how many entries it removed and the oldest and "
                    + "newest reference date among them, when it finished and how long it took. Child entry and "
                    + "response-time detail is not shown. Not scoped to any tenant. Supports optional date-range and search "
                    + "filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased random "
                    + "subset of matching rows instead of the most recent ones.",
                    CachePayloadLatestRemovalBatchService.RequiredPermissions,
                    CachePayloadLatestRemovalBatchService.RequiresLandlord));
        }
    }
}