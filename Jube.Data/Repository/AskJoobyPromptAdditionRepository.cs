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
using Jube.Data.Extensions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class AskJoobyPromptAdditionRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        private readonly AskJoobyPromptAdditionVersionRepository versionRepository = new(dbContext, tenantRegistryId);

        public Task<List<AskJoobyPromptAddition>> GetOrderByIdAsync(CancellationToken token = default)
        {
            return dbContext.AskJoobyPromptAddition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<List<AskJoobyPromptAddition>> GetOrderByIdActiveOnlyAsync(CancellationToken token = default)
        {
            return dbContext.AskJoobyPromptAddition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Active && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<AskJoobyPromptAddition> GetByGuidAsync(Guid guid,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyPromptAddition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Guid == guid && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public async Task<AskJoobyPromptAdditionWriteResult> UpsertAsync(Guid? guid, string scope, string body,
            string description, bool active, string changeNote,
            AskJoobyPromptAdditionAction action, int? revertedFromVersion, int? expectedVersion,
            CancellationToken token = default)
        {
            var outcome = AskJoobyPromptAdditionWriteOutcome.Written;
            var resultGuid = guid ?? Guid.NewGuid();

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var now = DateTime.UtcNow;
                    int id;
                    int version;

                    if (guid is null)
                    {
                        version = 1;

                        id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyPromptAddition
                        {
                            Guid = resultGuid,
                            TenantRegistryId = tenantRegistryId,
                            Scope = scope,
                            Body = body,
                            Description = description,
                            Active = active,
                            Version = version,
                            CreatedDate = now,
                            CreatedUser = userName,
                            UpdatedDate = now,
                            UpdatedUser = userName
                        }, token: token).ConfigureAwait(false);
                    }
                    else
                    {
                        var current = await GetByGuidAsync(guid.Value, token).ConfigureAwait(false);

                        if (current is null)
                        {
                            outcome = AskJoobyPromptAdditionWriteOutcome.NotFound;

                            return;
                        }

                        if (expectedVersion is not null && expectedVersion != current.Version)
                        {
                            outcome = AskJoobyPromptAdditionWriteOutcome.Conflict;

                            return;
                        }

                        id = current.Id;
                        version = current.Version + 1;

                        await dbContext.AskJoobyPromptAddition.Where(w => w.Id == id)
                            .Set(s => s.Scope, scope)
                            .Set(s => s.Body, body)
                            .Set(s => s.Description, description)
                            .Set(s => s.Active, active)
                            .Set(s => s.Version, version)
                            .Set(s => s.UpdatedDate, now)
                            .Set(s => s.UpdatedUser, userName)
                            .UpdateAsync(token).ConfigureAwait(false);
                    }

                    await versionRepository.InsertAsync(new AskJoobyPromptAdditionVersion
                    {
                        AskJoobyPromptAdditionId = id,
                        Guid = resultGuid,
                        TenantRegistryId = tenantRegistryId,
                        Scope = scope,
                        Body = body,
                        Description = description,
                        Active = active,
                        Version = version,
                        ActionId = (short)action,
                        RevertedFromVersion = revertedFromVersion,
                        ChangeNote = changeNote,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return new AskJoobyPromptAdditionWriteResult(AskJoobyPromptAdditionWriteOutcome.Conflict, resultGuid);
            }

            return new AskJoobyPromptAdditionWriteResult(outcome, resultGuid);
        }

        public async Task<AskJoobyPromptAdditionWriteOutcome> DeleteAsync(Guid guid,
            string changeNote, int? expectedVersion, CancellationToken token = default)
        {
            var outcome = AskJoobyPromptAdditionWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var current = await GetByGuidAsync(guid, token).ConfigureAwait(false);

                    if (current is null)
                    {
                        outcome = AskJoobyPromptAdditionWriteOutcome.NotFound;

                        return;
                    }

                    if (expectedVersion is not null && expectedVersion != current.Version)
                    {
                        outcome = AskJoobyPromptAdditionWriteOutcome.Conflict;

                        return;
                    }

                    var now = DateTime.UtcNow;
                    var version = current.Version + 1;

                    await dbContext.AskJoobyPromptAddition.Where(w => w.Id == current.Id)
                        .Set(s => s.Active, false)
                        .Set(s => s.Version, version)
                        .Set(s => s.Deleted, (byte)1)
                        .Set(s => s.DeletedDate, now)
                        .Set(s => s.DeletedUser, userName)
                        .Set(s => s.UpdatedDate, now)
                        .Set(s => s.UpdatedUser, userName)
                        .UpdateAsync(token).ConfigureAwait(false);

                    await versionRepository.InsertAsync(new AskJoobyPromptAdditionVersion
                    {
                        AskJoobyPromptAdditionId = current.Id,
                        Guid = current.Guid,
                        TenantRegistryId = tenantRegistryId,
                        Scope = current.Scope,
                        Body = current.Body,
                        Description = current.Description,
                        Active = false,
                        Version = version,
                        ActionId = (short)AskJoobyPromptAdditionAction.Delete,
                        ChangeNote = changeNote,
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return AskJoobyPromptAdditionWriteOutcome.Conflict;
            }

            return outcome;
        }
    }
}