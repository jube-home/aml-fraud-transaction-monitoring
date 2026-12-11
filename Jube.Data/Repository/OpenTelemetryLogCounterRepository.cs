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

using Jube.Data.Extensions;
using Jube.Data.Helpers;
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
    public class OpenTelemetryLogCounterRepository(DbContext dbContext, string userName = null)
    {
        public Task<List<OpenTelemetryLogCounter>> GetAsync(CancellationToken token = default)
        {
            return dbContext.OpenTelemetryLogCounter
                .Where(w => w.Deleted == 0 || w.Deleted == null)
                .OrderByDescending(o => o.Id)
                .ToListAsync(token);
        }

        public Task<List<OpenTelemetryLogCounter>> GetAllActiveAsync(CancellationToken token = default)
        {
            return dbContext.OpenTelemetryLogCounter
                .Where(w => (w.Deleted == 0 || w.Deleted == null) && w.Active == 1)
                .ToListAsync(token);
        }

        public Task<bool> ExistsByNameExceptIdAsync(string name, int excludingId, CancellationToken token = default)
        {
            var lowerName = name.ToLowerInvariant();

            return dbContext.OpenTelemetryLogCounter.AnyAsync(w =>
                w.Id != excludingId && (w.Deleted == 0 || w.Deleted == null) && w.Name.ToLower() == lowerName, token);
        }

        public Task<OpenTelemetryLogCounter> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.OpenTelemetryLogCounter.FirstOrDefaultAsync(w =>
                w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<OpenTelemetryLogCounter> InsertAsync(OpenTelemetryLogCounter model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<OpenTelemetryLogCounter> UpdateAsync(OpenTelemetryLogCounter model,
            CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var existing = await dbContext.OpenTelemetryLogCounter.FirstOrDefaultAsync(w =>
                w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            if (existing.Locked == 1)
            {
                throw new InvalidOperationException("The row is locked and cannot be deleted.");
            }

            await dbContext.OpenTelemetryLogCounter
                .Where(w => w.Id == id)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);
        }

        private async Task<OpenTelemetryLogCounter> UpdateVersionedAsync(OpenTelemetryLogCounter model,
            CancellationToken token)
        {
            var existing = await dbContext.OpenTelemetryLogCounter.FirstOrDefaultAsync(w =>
                w.Id == model.Id && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            if (existing.Locked == 1)
            {
                throw new InvalidOperationException("The row is locked and cannot be updated.");
            }

            await OptimisticConcurrency.ClaimAsync<OpenTelemetryLogCounter>(dbContext, existing.Id, model.Version,
                existing.Version, token);

            var version = (existing.Version ?? 0) + 1;
            var updatedDate = DateTime.UtcNow;

            await dbContext.OpenTelemetryLogCounter
                .Where(w => w.Id == model.Id)
                .Set(s => s.Name, model.Name)
                .Set(s => s.Description, model.Description)
                .Set(s => s.Regex, model.Regex)
                .Set(s => s.Active, model.Active)
                .Set(s => s.Locked, model.Locked)
                .Set(s => s.UpdatedDate, updatedDate)
                .Set(s => s.UpdatedUser, userName)
                .Set(s => s.Version, version)
                .UpdateAsync(token);

            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;
            model.UpdatedDate = updatedDate;
            model.UpdatedUser = userName;
            model.Version = version;

            return model;
        }
    }
}