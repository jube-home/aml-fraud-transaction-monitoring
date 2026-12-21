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
using LinqToDB.Data;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class CaseKeyJournalTagJobRowRepository(DbContext dbContext)
    {
        public Task<List<CaseKeyJournalTagJobRow>> GetByCaseKeyJournalTagJobIdAfterIdOrderByIdAsync(
            long caseKeyJournalTagJobId, long afterId, int take,
            CancellationToken token = default)
        {
            return dbContext.CaseKeyJournalTagJobRow
                .Where(w => w.CaseKeyJournalTagJobId == caseKeyJournalTagJobId && w.Id > afterId)
                .OrderBy(w => w.Id).Take(take).ToListAsync(token);
        }

        public async Task BulkInsertAsync(long caseKeyJournalTagJobId,
            IReadOnlyCollection<(Guid Transaction, string Previous)> rows,
            CancellationToken token = default)
        {
            if (rows.Count == 0)
            {
                return;
            }

            await dbContext.BulkCopyAsync(rows.Select(row => new CaseKeyJournalTagJobRow
            {
                CaseKeyJournalTagJobId = caseKeyJournalTagJobId,
                EntityAnalysisModelInstanceEntryGuid = row.Transaction,
                PreviousTagJson = row.Previous
            }), token).ConfigureAwait(false);
        }
    }
}