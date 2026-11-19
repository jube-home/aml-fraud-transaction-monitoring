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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Concurrency;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessTaskEmailRepository(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<long?> TryClaimAsync(string engineTaskId, string recipientUser, ProcessTaskEmailKind kind,
            CancellationToken token = default)
        {
            try
            {
                return await dbContext.InsertWithInt64IdentityAsync(new ProcessTaskEmail
                {
                    TenantRegistryId = tenantRegistryId,
                    EngineTaskId = engineTaskId,
                    RecipientUser = recipientUser,
                    KindId = (short)kind,
                    StatusId = (short)ProcessTaskEmailStatus.Sent,
                    CreatedDate = DateTime.UtcNow
                }, token: token).ConfigureAwait(false);
            }
            catch (Exception ex) when (UniqueViolationCheck.Is(ex))
            {
                return null;
            }
        }

        public Task<int> SetStatusAsync(long id, ProcessTaskEmailStatus status, CancellationToken token = default)
        {
            return dbContext.ProcessTaskEmail.Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .Set(s => s.StatusId, (short)status)
                .UpdateAsync(token);
        }
    }
}
