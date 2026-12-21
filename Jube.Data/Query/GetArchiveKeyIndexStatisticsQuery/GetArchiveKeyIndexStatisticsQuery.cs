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

namespace Jube.Data.Query.GetArchiveKeyIndexStatisticsQuery
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetArchiveKeyIndexStatisticsQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        select ic.relname::text as "IndexName",
                                               pg_relation_size(ic.oid)::bigint as "IndexSizeBytes",
                                               coalesce(s.idx_scan, 0)::bigint as "IndexScans",
                                               ix.indisunique as "IsUnique",
                                               ix.indisprimary as "IsPrimary",
                                               (ix.indisvalid and ix.indisready) as "IsValid",
                                               pg_get_expr(ix.indpred, ix.indrelid) as "Predicate",
                                               pg_get_indexdef(ix.indexrelid) as "Definition"
                                        from pg_index ix
                                        join pg_class ic on ic.oid = ix.indexrelid
                                        left join pg_stat_user_indexes s on s.indexrelid = ix.indexrelid
                                        where ix.indrelid = '"ArchiveKey"'::regclass
                                        order by pg_relation_size(ic.oid) desc, ic.relname
                                        """;

        public Task<List<GetArchiveKeyIndexStatisticsQueryDto>> ExecuteAsync(CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetArchiveKeyIndexStatisticsQueryDto>(Statement, token);
        }
    }
}