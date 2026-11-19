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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessOfferRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public const short StatusKind = 3;
        public const short WorkflowKind = 4;

        public Task<List<ProcessOffer>> ListAsync(CancellationToken token = default)
        {
            return dbContext.ProcessOffer
                .Where(w => w.TenantRegistryId == tenantRegistryId)
                .OrderBy(o => o.EntityKindId).ThenBy(o => o.EntityGuid).ThenBy(o => o.SortOrder).ThenBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<List<ProcessOffer>> ListForEntityAsync(short entityKindId, Guid entityGuid,
            CancellationToken token = default)
        {
            return dbContext.ProcessOffer
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EntityKindId == entityKindId
                                                                   && w.EntityGuid == entityGuid)
                .OrderBy(o => o.SortOrder).ThenBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<List<ProcessOffer>> ListForCaseAsync(Guid? statusGuid, Guid? workflowGuid,
            CancellationToken token = default)
        {
            if (statusGuid is not null)
            {
                var offered = await ListForEntityAsync(StatusKind, statusGuid.Value, token).ConfigureAwait(false);

                if (offered.Count > 0)
                {
                    return offered;
                }
            }

            return workflowGuid is null
                ? []
                : await ListForEntityAsync(WorkflowKind, workflowGuid.Value, token).ConfigureAwait(false);
        }

        public async Task<List<ProcessOffer>> ReplaceAsync(short entityKindId, Guid entityGuid,
            IReadOnlyList<string> definitionKeys, CancellationToken token = default)
        {
            await AdvancedAnalyticsRunGuard.InTransactionAsync(dbContext, async () =>
            {
                await dbContext.ProcessOffer
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.EntityKindId == entityKindId
                                                                       && w.EntityGuid == entityGuid)
                    .DeleteAsync(token).ConfigureAwait(false);

                for (var i = 0; i < definitionKeys.Count; i++)
                {
                    await dbContext.InsertAsync(new ProcessOffer
                    {
                        Guid = Guid.NewGuid(),
                        TenantRegistryId = tenantRegistryId,
                        EntityKindId = entityKindId,
                        EntityGuid = entityGuid,
                        DefinitionKey = definitionKeys[i],
                        SortOrder = i,
                        CreatedUser = userName,
                        CreatedDate = DateTime.UtcNow
                    }, token: token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);

            return await ListForEntityAsync(entityKindId, entityGuid, token).ConfigureAwait(false);
        }
    }
}
