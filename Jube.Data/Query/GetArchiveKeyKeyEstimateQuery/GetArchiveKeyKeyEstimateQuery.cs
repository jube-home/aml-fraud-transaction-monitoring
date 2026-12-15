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

namespace Jube.Data.Query.GetArchiveKeyKeyEstimateQuery
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetArchiveKeyKeyEstimateQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        select k.key as "Key",
                                               k.freq::float8 as "Frequency",
                                               (k.freq * greatest(c.reltuples, 0))::float8 as "EstimatedRows"
                                        from pg_stats s
                                        join pg_class c on c.oid = '"ArchiveKey"'::regclass
                                        cross join lateral unnest(s.most_common_vals::text::text[], s.most_common_freqs) as k(key, freq)
                                        where s.schemaname = current_schema()
                                          and s.tablename = 'ArchiveKey'
                                          and s.attname = 'Key'
                                        order by k.freq desc, k.key
                                        """;

        public Task<List<GetArchiveKeyKeyEstimateQueryDto>> ExecuteAsync(CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetArchiveKeyKeyEstimateQueryDto>(Statement, token);
        }
    }
}