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

namespace Jube.Data.Query.GetCaseKeyJournalPayloadScanRowsQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyLookup;
    using GetCaseKeyJournalRowsQuery;
    using log4net;
    using Reporting;

    public class GetCaseKeyJournalPayloadScanRowsQuery(string connectionString, ILog log)
    {
        public const int PageSize = 100;
        public const int MaximumPageSize = 1000;

        public static int LimitOf(int? requested)
        {
            return Math.Clamp(requested ?? PageSize, 1, MaximumPageSize);
        }

        internal static string Statement(int entityAnalysisModelId, string user, string facet, string member,
            string value, DateTime from, DateTime to, double responseElevation, int activationRuleCount, int limit,
            List<object> tokens, Func<List<object>, string> filter = null)
        {
            tokens.AddRange([entityAnalysisModelId, user, facet, member, value]);

            var sql = ArchiveKeyLookupSql.Select +
                      "from \"Archive\" a " +
                      "inner join \"EntityAnalysisModel\" m on m.\"Id\" = a.\"EntityAnalysisModelId\" " +
                      "where a.\"EntityAnalysisModelId\" = (@1) " +
                      $"and {ArchiveKeyLookupSql.TenantExists}(@2)) " +
                      "and a.\"Json\" -> ((@3)::text) ->> ((@4)::text) = (@5) " +
                      GetCaseKeyJournalRowsQuery.FilterPredicate(filter, tokens) +
                      GetCaseKeyJournalRowsQuery.WindowPredicate(tokens, from, to, responseElevation,
                          activationRuleCount);

            tokens.Add(limit);

            return sql + $"order by a.\"Id\" desc limit (@{tokens.Count})";
        }

        public async Task<List<GetCaseKeyJournalRowsQueryDto>> ExecuteAsync(int entityAnalysisModelId, string user,
            string facet, string member, string value, DateTime from, DateTime to, double responseElevation,
            int activationRuleCount, int limit, Func<List<object>, string> filter = null,
            CancellationToken token = default)
        {
            var tokens = new List<object>();
            var sql = Statement(entityAnalysisModelId, user, facet, member, value, from, to, responseElevation,
                activationRuleCount, limit, tokens, filter);

            using var postgres = new Postgres(connectionString, log, consumer: "CaseKeyJournal");

            await postgres.PrepareAsync(sql, tokens, token).ConfigureAwait(false);

            var records = await postgres.ExecuteByOrderedParametersAsync(sql, tokens, token).ConfigureAwait(false);

            return [..records.Select(GetCaseKeyJournalRowsQuery.Map)];
        }
    }
}
