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
using Npgsql;

namespace Jube.Data.Repository
{
    public class PlatformHoldNodeRepository(DbContext dbContext)
    {
        public Task<List<PlatformHoldNode>> GetOrderByInstanceAsync(CancellationToken token = default)
        {
            return dbContext.PlatformHoldNode
                .OrderBy(o => o.Instance)
                .ToListAsync(token);
        }

        public async Task UpsertAsync(PlatformHoldNode model, CancellationToken token = default)
        {
            model.ReportedDate = DateTime.UtcNow;

            if (await UpdateAsync(model, token).ConfigureAwait(false) > 0)
            {
                return;
            }

            try
            {
                await dbContext.InsertAsync(model, token: token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await UpdateAsync(model, token).ConfigureAwait(false);
            }
        }

        private Task<int> UpdateAsync(PlatformHoldNode model, CancellationToken token)
        {
            var instance = model.Instance;

            return dbContext.PlatformHoldNode
                .Where(w => w.Instance == instance)
                .Set(s => s.ReportedDate, model.ReportedDate)
                .Set(s => s.AppliedVersion, model.AppliedVersion)
                .Set(s => s.Held, model.Held)
                .Set(s => s.InvokeInFlight, model.InvokeInFlight)
                .Set(s => s.JobsRunning, model.JobsRunning)
                .Set(s => s.RequestsInFlight, model.RequestsInFlight)
                .Set(s => s.Quiesced, model.Quiesced)
                .Set(s => s.Stopped, model.Stopped)
                .UpdateAsync(token);
        }

        public Task<int> MarkStoppedAsync(string instance, DateTime now, CancellationToken token = default)
        {
            return dbContext.PlatformHoldNode
                .Where(w => w.Instance == instance)
                .Set(s => s.ReportedDate, now)
                .Set(s => s.Stopped, true)
                .UpdateAsync(token);
        }
    }
}
