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
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using System.Linq;
    using Jube.Data.Query;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class EntityAnalysisModelSynchronisationNodeStatusEntryRepository(DbContext dbContext)
    {
        public async Task<List<EntityAnalysisModelSynchronisationNodeStatusEntry>> GetLiveWithTenantAndInstanceAsync(
            DateTime now, CancellationToken token = default)
        {
            var cutoff = EngineInstanceLiveness.CutoffFrom(now);

            return await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.Deleted == 0 && w.HeartbeatDate > cutoff && w.TenantRegistryId != null
                            && w.Instance != null)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public async Task UpsertSynchronisationAsync(
            EntityAnalysisModelSynchronisationNodeStatusEntry model, DateTime? synchronisedDate = null,
            CancellationToken token = default)
        {
            var stamp = synchronisedDate ?? DateTime.UtcNow;

            var existing = await
                dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                    .FirstOrDefaultAsync(w
                        => w.TenantRegistryId == model.TenantRegistryId
                           && w.Instance == model.Instance, token).ConfigureAwait(false);

            if (existing == null)
            {
                model.SynchronisedDate = stamp;
                model.HeartbeatDate = DateTime.UtcNow;
                model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);
            }
            else
            {
                existing.SynchronisedDate = stamp;
                existing.HeartbeatDate = DateTime.UtcNow;
                Revive(existing);
                await dbContext.UpdateAsync(existing, token: token).ConfigureAwait(false);
            }
        }

        public async Task UpsertHeartbeatAsync(
            EntityAnalysisModelSynchronisationNodeStatusEntry model, CancellationToken token = default)
        {
            var existing =
                await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                    .FirstOrDefaultAsync(w
                        => w.TenantRegistryId == model.TenantRegistryId
                           && w.Instance == model.Instance, token).ConfigureAwait(false);

            if (existing == null)
            {
                model.SynchronisedDate = DateTime.UtcNow;
                model.HeartbeatDate = DateTime.UtcNow;
                model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);
            }
            else
            {
                existing.HeartbeatDate = DateTime.UtcNow;

                if (existing.Deleted == 1)
                {
                    existing.SynchronisedDate = existing.HeartbeatDate;
                }

                Revive(existing);
                await dbContext.UpdateAsync(existing, token: token).ConfigureAwait(false);
            }
        }

        public Task<int> DeleteSilentAsync(int tenantRegistryId, string keepInstance, DateTime now,
            CancellationToken token = default)
        {
            var cutoff = EngineInstanceLiveness.CutoffFrom(now);

            return dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.Instance != keepInstance
                                                                   && (w.HeartbeatDate == null ||
                                                                       w.HeartbeatDate <= cutoff))
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, now)
                .Set(s => s.DeletedUser, keepInstance)
                .UpdateAsync(token);
        }

        public Task<int> RetireInstanceAsync(string instance, DateTime now, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.Instance == instance && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, now)
                .Set(s => s.DeletedUser, instance)
                .UpdateAsync(token);
        }

        private static void Revive(EntityAnalysisModelSynchronisationNodeStatusEntry entry)
        {
            entry.Deleted = 0;
            entry.DeletedDate = null;
            entry.DeletedUser = null;
        }
    }
}