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
    using Npgsql;
    using Poco;

    public class GraphEntityMatchRepository(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<GraphEntityMatch>> GetByDecisionIdOrderByPosteriorDescAsync(short? decisionId, int take,
            CancellationToken token = default)
        {
            return dbContext.GraphEntityMatch
                .Where(w => w.TenantRegistryId == tenantRegistryId &&
                            (decisionId == null || w.DecisionId == decisionId))
                .OrderByDescending(o => o.Posterior).ThenBy(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<List<GraphEntityMatch>> GetByNodeIdOrderByPosteriorDescAsync(long nodeId,
            CancellationToken token = default)
        {
            return dbContext.GraphEntityMatch
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.NodeIdA == nodeId || w.NodeIdB == nodeId))
                .OrderByDescending(o => o.Posterior).ToListAsync(token);
        }

        public Task<GraphEntityMatch> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.GraphEntityMatch.FirstOrDefaultAsync(w => w.TenantRegistryId == tenantRegistryId
                                                                       && w.Id == id, token);
        }

        public async Task<bool> InsertIfNewAsync(GraphEntityMatch model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;

            try
            {
                await dbContext.InsertAsync(model, token: token).ConfigureAwait(false);

                return true;
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return false;
            }
        }

        public Task<int> DecideAsync(long id, short decision, string user, string note,
            CancellationToken token = default)
        {
            return dbContext.GraphEntityMatch.Where(w => w.TenantRegistryId == tenantRegistryId && w.Id == id)
                .Set(s => s.DecisionId, decision).Set(s => s.DecidedUser, user)
                .Set(s => s.DecidedDate, DateTime.UtcNow).Set(s => s.DecisionNote, note)
                .UpdateAsync(token);
        }

        public Task<int> UpdateDecidedDateClearedAsync(long id, CancellationToken token = default)
        {
            return dbContext.GraphEntityMatch.Where(w => w.TenantRegistryId == tenantRegistryId
                                                         && w.Id == id)
                .Set(s => s.DecidedDate, (DateTime?)null)
                .UpdateAsync(token);
        }
    }
}