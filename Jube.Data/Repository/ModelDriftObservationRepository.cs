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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ModelDriftObservationRepository(DbContext dbContext)
    {
        public Task<ModelDriftObservation> GetLastByEntityAnalysisModelIdSourceIdScoreNameAsync(
            int entityAnalysisModelId, short sourceId, string scoreName, CancellationToken token = default)
        {
            return dbContext.ModelDriftObservation
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId && w.SourceId == sourceId
                                                                             && w.ScoreName == scoreName)
                .OrderByDescending(o => o.ObservedDate).ThenByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<string>> GetScoreNamesByModelGuidSourceIdAsync(Guid modelGuid, short sourceId,
            CancellationToken token = default)
        {
            return dbContext.ModelDriftObservation
                .Where(w => w.ModelGuid == modelGuid && w.SourceId == sourceId)
                .Select(s => s.ScoreName).Distinct()
                .ToListAsync(token);
        }

        public Task<bool> ExistsByEntityAnalysisModelIdSourceIdScoreNameIdentifiedAsync(int entityAnalysisModelId,
            short sourceId, string scoreName, CancellationToken token = default)
        {
            return dbContext.ModelDriftObservation
                .AnyAsync(w => w.EntityAnalysisModelId == entityAnalysisModelId && w.SourceId == sourceId
                    && w.ScoreName == scoreName && w.ModelGuid != null, token);
        }

        public Task<ModelDriftObservation> GetLastByModelGuidSourceIdAsync(Guid modelGuid, short sourceId,
            CancellationToken token = default)
        {
            return dbContext.ModelDriftObservation
                .Where(w => w.ModelGuid == modelGuid && w.SourceId == sourceId)
                .OrderByDescending(o => o.ObservedDate).ThenByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ModelDriftObservation> InsertAsync(ModelDriftObservation model,
            CancellationToken token = default)
        {
            await dbContext.InsertAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<List<ModelDriftObservation>> GetByTenantRegistryIdEntityAnalysisModelIdOrderByObservedDateDescAsync(
            int tenantRegistryId, int entityAnalysisModelId, int take, CancellationToken token = default)
        {
            return dbContext.ModelDriftObservation
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderByDescending(o => o.ObservedDate).Take(take)
                .ToListAsync(token);
        }
    }
}