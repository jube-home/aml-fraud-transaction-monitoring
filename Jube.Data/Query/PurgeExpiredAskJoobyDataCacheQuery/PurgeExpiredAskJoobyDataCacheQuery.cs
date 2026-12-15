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

using Jube.Data.Context;
using LinqToDB.Data;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Data.Query.PurgeExpiredAskJoobyDataCacheQuery
{
    public class PurgeExpiredAskJoobyDataCacheQuery(DbContext dbContext)
    {
        public async Task<long> ExecuteAsync(int chunkSize,
            CancellationToken token = default)
        {
            var sql = $"""
                       DELETE FROM "AskJoobyDataCache"
                       WHERE "Id" IN (SELECT "Id" FROM "AskJoobyDataCache"
                                      WHERE "ExpiresAt" < (now() at time zone 'utc') ORDER BY "Id" LIMIT {chunkSize})
                       RETURNING 1
                       """;

            var deleted = await dbContext.QueryToListAsync<int>(sql, token).ConfigureAwait(false);

            return deleted.Count;
        }
    }
}