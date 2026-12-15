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
    using System.Collections.Generic;
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class CaseAgentReplayResultRepository(DbContext dbContext)
    {
        public Task<CaseAgentReplayResult> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.CaseAgentReplayResult.FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<int> SetDispositionAsync(long id, short dispositionId, string userName,
            CancellationToken token = default)
        {
            return dbContext.CaseAgentReplayResult.Where(w => w.Id == id)
                .Set(s => s.DispositionId, dispositionId).Set(s => s.DispositionUser, userName)
                .Set(s => s.DispositionDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task<List<CaseAgentReplayResult>> GetByReplayGuidOrderByCaseIdAsync(Guid replayGuid,
            CancellationToken token = default)
        {
            return dbContext.CaseAgentReplayResult.Where(w => w.ReplayGuid == replayGuid).OrderBy(o => o.CaseId)
                .ToListAsync(token);
        }
    }
}