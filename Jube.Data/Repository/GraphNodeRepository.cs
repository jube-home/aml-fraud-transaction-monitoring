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

    public class GraphNodeRepository(DbContext dbContext, int tenantRegistryId)
    {
        public Task<GraphNode> GetByKeyValueAsync(string key, string value, CancellationToken token = default)
        {
            return dbContext.GraphNode.FirstOrDefaultAsync(n => n.TenantRegistryId == tenantRegistryId
                                                                && n.Key == key && n.Value == value, token);
        }

        public Task<GraphNode> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.GraphNode.FirstOrDefaultAsync(n => n.TenantRegistryId == tenantRegistryId && n.Id == id,
                token);
        }

        public Task<List<GraphNode>> GetByIdsAsync(IReadOnlyCollection<long> ids,
            CancellationToken token = default)
        {
            return dbContext.GraphNode.Where(n => n.TenantRegistryId == tenantRegistryId && ids.Contains(n.Id))
                .ToListAsync(token);
        }

        public Task<int> SetHubOverrideAsync(long id, byte overrideId,
            CancellationToken token = default)
        {
            return dbContext.GraphNode.Where(n => n.TenantRegistryId == tenantRegistryId && n.Id == id)
                .Set(n => n.HubOverrideId, overrideId)
                .Set(n => n.Hub, n => overrideId == 2 ? (byte)1 : overrideId == 1 ? (byte)0 : n.Hub)
                .UpdateAsync(token);
        }

        public Task<List<GraphNode>> GetHubsOrderByDegreeDescAsync(int limit, CancellationToken token = default)
        {
            return dbContext.GraphNode
                .Where(n => n.TenantRegistryId == tenantRegistryId && (n.Hub == 1 || n.HubOverrideId != 0))
                .OrderByDescending(n => n.Degree).ThenBy(n => n.Id).Take(limit).ToListAsync(token);
        }

        public Task<List<GraphNode>> GetByCommunityIdOrderByPageRankDescAsync(long communityId,
            int take, CancellationToken token = default)
        {
            return dbContext.GraphNode
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.CommunityId == communityId)
                .OrderByDescending(o => o.PageRank).ThenBy(o => o.Id).Take(take)
                .ToListAsync(token);
        }

        public Task<List<GraphNode>> GetDistanceToConfirmedAsync(CancellationToken token = default)
        {
            return dbContext.GraphNode
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.DistanceToConfirmed != null)
                .Select(s => new GraphNode { Id = s.Id, DistanceToConfirmed = s.DistanceToConfirmed })
                .ToListAsync(token);
        }

        public Task<List<GraphNode>> GetValueByKeyOrderByIdAsync(string key, int take,
            CancellationToken token = default)
        {
            return dbContext.GraphNode
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Key == key)
                .OrderBy(o => o.Id).Take(take)
                .Select(s => new GraphNode { Id = s.Id, Value = s.Value })
                .ToListAsync(token);
        }
    }
}
