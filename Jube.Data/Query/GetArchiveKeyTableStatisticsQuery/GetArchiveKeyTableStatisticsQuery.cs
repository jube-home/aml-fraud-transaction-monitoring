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

namespace Jube.Data.Query.GetArchiveKeyTableStatisticsQuery
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetArchiveKeyTableStatisticsQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        select c.relname::text as "TableName",
                                               greatest(c.reltuples, 0)::float8 as "EstimatedRows",
                                               pg_table_size(c.oid)::bigint as "TableSizeBytes",
                                               pg_total_relation_size(c.oid)::bigint as "TotalSizeBytes",
                                               coalesce(s.n_live_tup, 0)::bigint as "LiveTuples",
                                               coalesce(s.n_dead_tup, 0)::bigint as "DeadTuples",
                                               coalesce(s.n_mod_since_analyze, 0)::bigint as "ModificationsSinceAnalyse",
                                               (greatest(s.last_vacuum, s.last_autovacuum) at time zone 'utc') as "LastVacuumDate",
                                               (greatest(s.last_analyze, s.last_autoanalyze) at time zone 'utc') as "LastAnalyseDate"
                                        from pg_class c
                                        left join pg_stat_user_tables s on s.relid = c.oid
                                        where c.relnamespace = current_schema()::regnamespace
                                          and c.relkind = 'r'
                                          and c.relname in ('ArchiveKey', 'Archive')
                                        order by c.relname
                                        """;

        public Task<List<GetArchiveKeyTableStatisticsQueryDto>> ExecuteAsync(CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetArchiveKeyTableStatisticsQueryDto>(Statement, token);
        }
    }
}