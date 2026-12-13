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
using Jube.Data.Helpers;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyModelProfileRepository(DbContext dbContext, string userName)
    {
        public async Task<AskJoobyModelProfile> InsertAsync(AskJoobyModelProfile model,
            CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.Version = 1;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.UpdatedUser = null;
            model.UpdatedDate = null;
            model.ProtectedApiKey = null;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<AskJoobyModelProfile> UpdateAsync(AskJoobyModelProfile model,
            CancellationToken token = default)
        {
            var existing = await GetByIdAsync(model.Id, token).ConfigureAwait(false);

            if (existing is null)
            {
                return null;
            }

            OptimisticConcurrency.Verify(model.Version, existing.Version);

            model.Version = existing.Version + 1;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;

            await dbContext.AskJoobyModelProfile.Where(w => w.Id == model.Id && w.Deleted == 0)
                .Set(s => s.Name, model.Name)
                .Set(s => s.Description, model.Description)
                .Set(s => s.Endpoint, model.Endpoint)
                .Set(s => s.Model, model.Model)
                .Set(s => s.ThinkingDialectId, model.ThinkingDialectId)
                .Set(s => s.EnableThinking, model.EnableThinking)
                .Set(s => s.ThinkingEffort, model.ThinkingEffort)
                .Set(s => s.PlanningCallThinking, model.PlanningCallThinking)
                .Set(s => s.Temperature, model.Temperature)
                .Set(s => s.MaxOutputTokens, model.MaxOutputTokens)
                .Set(s => s.ContextWindowTokens, model.ContextWindowTokens)
                .Set(s => s.MemoryTierId, model.MemoryTierId)
                .Set(s => s.ParameterBillions, model.ParameterBillions)
                .Set(s => s.InputPricePerMillion, model.InputPricePerMillion)
                .Set(s => s.OutputPricePerMillion, model.OutputPricePerMillion)
                .Set(s => s.ThirdParty, model.ThirdParty)
                .Set(s => s.Baseline, model.Baseline)
                .Set(s => s.Active, model.Active)
                .Set(s => s.Version, model.Version)
                .Set(s => s.UpdatedDate, model.UpdatedDate)
                .Set(s => s.UpdatedUser, model.UpdatedUser)
                .UpdateAsync(token).ConfigureAwait(false);

            return await GetByIdAsync(model.Id, token).ConfigureAwait(false);
        }

        public Task<int> UpdateProtectedApiKeyAsync(int id, string protectedKey, string updatedBy,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.Where(w => w.Id == id && w.Deleted == 0)
                .Set(s => s.ProtectedApiKey, protectedKey)
                .Set(s => s.UpdatedUser, updatedBy)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> DeleteAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.Where(w => w.Guid == guid && w.Deleted == 0)
                .Set(s => s.Deleted, (short)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ProtectedApiKey, (string)null)
                .Set(s => s.Baseline, (short)0)
                .UpdateAsync(token);
        }

        public Task<AskJoobyModelProfile> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.FirstOrDefaultAsync(w => w.Guid == guid && w.Deleted == 0, token);
        }

        public Task<AskJoobyModelProfile> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.FirstOrDefaultAsync(w => w.Id == id && w.Deleted == 0, token);
        }

        public Task<List<AskJoobyModelProfile>> GetAsync(CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.Where(w => w.Deleted == 0).OrderBy(o => o.Name).ToListAsync(token);
        }

        public Task<bool> ExistsByNameAsync(string name, Guid? excludeGuid = null, CancellationToken token = default)
        {
            var lowered = name.ToLowerInvariant();

            return dbContext.AskJoobyModelProfile.AnyAsync(
                w => w.Deleted == 0 && w.Name.ToLower() == lowered && (excludeGuid == null || w.Guid != excludeGuid),
                token);
        }

        public Task<bool> ExistsOtherBaselineAsync(Guid? excludeGuid = null, CancellationToken token = default)
        {
            return dbContext.AskJoobyModelProfile.AnyAsync(
                w => w.Deleted == 0 && w.Baseline == 1 && (excludeGuid == null || w.Guid != excludeGuid), token);
        }
    }
}