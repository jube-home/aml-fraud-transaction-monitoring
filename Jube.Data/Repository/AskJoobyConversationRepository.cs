/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyConversationRepository(
        DbContext dbContext,
        int tenantRegistryId,
        string userName = null,
        bool restrictToOwner = false)
    {
        private const byte UserOrigin = (byte)AskJoobyConversationOrigin.User;

        private IQueryable<AskJoobyConversation> Visible()
        {
            var query = dbContext.AskJoobyConversation
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null));

            if (!restrictToOwner)
            {
                return query;
            }

            var owner = (userName ?? string.Empty).ToLowerInvariant();

            return query.Where(w => w.CreatedUser != null && w.CreatedUser.ToLower() == owner);
        }

        public Task<AskJoobyConversation> GetByIdAsync(int id, CancellationToken token = default)
        {
            return Visible().FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<AskJoobyConversation> GetByIdIncludingDeletedAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyConversation
                .FirstOrDefaultAsync(w => w.Id == id && w.TenantRegistryId == tenantRegistryId, token);
        }

        public Task<DateTime?> GetLastCreatedDateByOriginAsync(AskJoobyConversationOrigin origin,
            CancellationToken token = default)
        {
            var originId = (byte)origin;

            return dbContext.AskJoobyConversation
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.OriginId == originId)
                .MaxAsync(m => m.CreatedDate, token);
        }

        public async Task<AskJoobyConversation> InsertAsync(AskJoobyConversation model,
            CancellationToken token = default)
        {
            model.TenantRegistryId = tenantRegistryId;
            model.Guid = Guid.NewGuid();
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.OriginId ??= UserOrigin;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task UpdateTitleAsync(int id, string title, CancellationToken token = default)
        {
            var existing = await GetByIdAsync(id, token).ConfigureAwait(false);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var version = (existing.Version ?? 0) + 1;

            await dbContext.AskJoobyConversation
                .Where(w => w.Id == id)
                .Set(s => s.Title, title)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.UpdatedUser, userName)
                .Set(s => s.Version, version)
                .UpdateAsync(token);
        }

        public Task TouchAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyConversation
                .Where(w => w.Id == id)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.UpdatedUser, userName)
                .UpdateAsync(token);
        }

        public async Task<string> TryClaimTurnAsync(int id, int staleSeconds, CancellationToken token = default)
        {
            var claim = Guid.NewGuid().ToString("N");

            var rows = await dbContext.AskJoobyConversation
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId
                                       && (w.TurnClaimToken == null
                                           || w.TurnClaimDate < Sql.DateAdd(Sql.DateParts.Second, -staleSeconds,
                                               Sql.CurrentTimestampUtc)))
                .Set(s => s.TurnClaimToken, claim)
                .Set(s => s.TurnClaimDate, Sql.CurrentTimestampUtc)
                .UpdateAsync(token).ConfigureAwait(false);

            return rows == 1 ? claim : null;
        }

        public async Task<bool> RefreshTurnClaimAsync(int id, string claim, CancellationToken token = default)
        {
            var rows = await dbContext.AskJoobyConversation
                .Where(w => w.Id == id && w.TurnClaimToken == claim)
                .Set(s => s.TurnClaimDate, Sql.CurrentTimestampUtc)
                .UpdateAsync(token).ConfigureAwait(false);

            return rows == 1;
        }

        public Task<int> ReleaseTurnClaimAsync(int id, string claim, CancellationToken token = default)
        {
            return dbContext.AskJoobyConversation
                .Where(w => w.Id == id && w.TurnClaimToken == claim)
                .Set(s => s.TurnClaimToken, (string)null)
                .Set(s => s.TurnClaimDate, (DateTime?)null)
                .UpdateAsync(token);
        }

        public Task<bool> IsTurnClaimedAsync(int id, int staleSeconds, CancellationToken token = default)
        {
            return dbContext.AskJoobyConversation
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.TurnClaimToken != null
                            && w.TurnClaimDate >= Sql.DateAdd(Sql.DateParts.Second, -staleSeconds,
                                Sql.CurrentTimestampUtc))
                .AnyAsync(token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await Visible()
                .Where(w => w.Id == id)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }
    }
}