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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetGraphBuildWindowQuery
{
    public class GetGraphBuildWindowQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT k."Id", k."EntityAnalysisModelInstanceEntryGuid"
                                   FROM "ArchiveKey" k
                                   WHERE k."Id" > @watermark AND k."Id" <= @horizon AND k."Deleted" = 0
                                   ORDER BY k."Id"
                                   LIMIT @size
                                   """;

        public Task<List<GetGraphBuildWindowQueryDto>> ExecuteAsync(long watermark, long horizon, int size,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetGraphBuildWindowQueryDto>(Sql, token,
                new DataParameter("watermark", watermark, DataType.Int64),
                new DataParameter("horizon", horizon, DataType.Int64),
                new DataParameter("size", size, DataType.Int32));
        }
    }
}