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

namespace Jube.Data.Query.GetArchiveKeyReindexArchiveSizeQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetArchiveKeyReindexArchiveSizeQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        select coalesce(max("Id"), 0)::bigint as "HighWaterMarkId",
                                               coalesce((select c.reltuples::float8 from pg_class c where c.oid = to_regclass('"Archive"')), 0) as "EstimatedRows"
                                        from "Archive"
                                        """;

        public async Task<GetArchiveKeyReindexArchiveSizeQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<GetArchiveKeyReindexArchiveSizeQueryDto>(Statement, token)
                .ConfigureAwait(false);

            return rows.Single();
        }
    }
}