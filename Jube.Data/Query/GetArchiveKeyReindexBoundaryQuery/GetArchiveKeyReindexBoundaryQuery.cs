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

namespace Jube.Data.Query.GetArchiveKeyReindexBoundaryQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class GetArchiveKeyReindexBoundaryQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        select max("Id") from (select "Id" from "Archive" where "Id" > @lo and "Id" <= @hwm and "EntityAnalysisModelId" = any(@models) order by "Id" limit @batch) b
                                        """;

        public Task<long?> ExecuteAsync(long lo, long highWaterMark, int[] entityAnalysisModelIds, int batchSize,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<long?>(Statement, token,
                new DataParameter("lo", lo, DataType.Int64),
                new DataParameter("hwm", highWaterMark, DataType.Int64),
                new DataParameter("models", entityAnalysisModelIds),
                new DataParameter("batch", batchSize, DataType.Int32));
        }
    }
}