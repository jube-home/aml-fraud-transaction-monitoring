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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Models;
    using Poco;

    public class GraphEdgeRepository(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<GraphEdge>> GetByIdsAsync(IReadOnlyCollection<long> ids,
            CancellationToken token = default)
        {
            return dbContext.GraphEdge.Where(e => e.TenantRegistryId == tenantRegistryId && ids.Contains(e.Id))
                .ToListAsync(token);
        }

        public Task<GraphEdge> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.GraphEdge.FirstOrDefaultAsync(e => e.TenantRegistryId == tenantRegistryId && e.Id == id,
                token);
        }

        public async Task<List<GraphEdge>> GetByNodeIdAsync(long nodeId, int limit,
            CancellationToken token = default)
        {
            var outbound = await dbContext.GraphEdge
                .Where(e => e.TenantRegistryId == tenantRegistryId && e.FromNodeId == nodeId)
                .OrderByDescending(e => e.Weight).ThenBy(e => e.Id).Take(limit).ToListAsync(token);
            var inbound = await dbContext.GraphEdge
                .Where(e => e.TenantRegistryId == tenantRegistryId && e.ToNodeId == nodeId && e.FromNodeId != nodeId)
                .OrderByDescending(e => e.Weight).ThenBy(e => e.Id).Take(limit).ToListAsync(token);

            return outbound.Concat(inbound).ToList();
        }

        public Task<List<GraphEdge>> GetByNodeIdAsync(long nodeId,
            CancellationToken token = default)
        {
            return dbContext.GraphEdge.Where(e => e.TenantRegistryId == tenantRegistryId && e.FromNodeId == nodeId)
                .Concat(dbContext.GraphEdge.Where(e => e.TenantRegistryId == tenantRegistryId && e.ToNodeId == nodeId
                                                        && e.FromNodeId != nodeId))
                .ToListAsync(token);
        }

        public Task<int> UpdateRestrictedByGraphRegistryEdgeGuidAsync(Guid graphRegistryEdgeGuid, byte restricted,
            CancellationToken token = default)
        {
            return dbContext.GraphEdge
                .Where(e => e.TenantRegistryId == tenantRegistryId && e.GraphRegistryEdgeGuid == graphRegistryEdgeGuid
                                                                   && e.Restricted != restricted)
                .Set(e => e.Restricted, restricted)
                .UpdateAsync(token);
        }

        public Task<int> ApplyRetractionAsync(long edgeId, int count, double amountSum, double decayedCount,
            double decayedAmount, DateTime decayedAt, double kindPrior, CancellationToken token = default)
        {
            return dbContext.GraphEdge.Where(e => e.TenantRegistryId == tenantRegistryId
                    && e.Id == edgeId)
                .Set(e => e.Count, count)
                .Set(e => e.AmountSum, amountSum)
                .Set(e => e.DecayedCount, decayedCount)
                .Set(e => e.DecayedAmount, decayedAmount)
                .Set(e => e.DecayedAt, decayedAt)
                .Set(e => e.Weight, e => (float)(kindPrior * e.Confidence * e.Specificity
                                                 * (1 + Math.Log(1 + decayedCount)) * (1 + decayedAmount)))
                .UpdateAsync(token);
        }
    }
}
