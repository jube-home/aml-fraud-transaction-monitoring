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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetGraphBuildStartQuery
{
    public class GetGraphBuildStartQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT MIN(k."Id") AS "FirstArchiveKeyId"
                                   FROM "ArchiveKey" k
                                   WHERE k."Deleted" = 0 AND EXISTS (
                                       SELECT 1 FROM "Archive" a
                                       WHERE a."EntityAnalysisModelInstanceEntryGuid" = k."EntityAnalysisModelInstanceEntryGuid"
                                       AND a."CreatedDate" >= @since)
                                   """;

        public async Task<long> ExecuteAsync(DateTime since, CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<GetGraphBuildStartQueryDto>(Sql, token,
                new DataParameter("since", since, DataType.DateTime2)).ConfigureAwait(false);
            var first = rows.FirstOrDefault()?.FirstArchiveKeyId;

            return first.HasValue ? first.Value - 1 : 0;
        }
    }
}