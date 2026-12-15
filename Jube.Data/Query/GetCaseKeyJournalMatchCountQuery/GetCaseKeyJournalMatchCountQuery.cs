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

namespace Jube.Data.Query.GetCaseKeyJournalMatchCountQuery
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading.Tasks;
    using System.Threading;
    using System;
    using Jube.Data.Query.ArchiveKeyLookup;
    using Jube.Data.Query.GetCaseKeyJournalRowsQuery;
    using Jube.Data.Reporting;
    using log4net;

    public class GetCaseKeyJournalMatchCountQuery(string connectionString, ILog log)
    {
        internal static string Statement(int entityAnalysisModelId, string user, ArchiveKeyPredicate key,
            DateTime from, DateTime to, double responseElevation, int activationRuleCount, int maximum,
            List<object> tokens, Func<List<object>, string> filter = null)
        {
            tokens.AddRange([entityAnalysisModelId, user]);
            var sql = "select count(*) as \"Count\" from (select 1 " +
                      ArchiveKeyLookupSql.Scope(key, tokens) +
                      GetCaseKeyJournalRowsQuery.FilterPredicate(filter, tokens) +
                      GetCaseKeyJournalRowsQuery.WindowPredicate(tokens, from, to, responseElevation,
                          activationRuleCount);

            tokens.Add(maximum);

            return sql + $"limit (@{tokens.Count})) counted";
        }

        public async Task<int> ExecuteAsync(int entityAnalysisModelId, string user, ArchiveKeyPredicate key,
            DateTime from, DateTime to, double responseElevation, int activationRuleCount, int maximum,
            Func<List<object>, string> filter = null,
            CancellationToken token = default)
        {
            var tokens = new List<object>();
            var sql = Statement(entityAnalysisModelId, user, key, from, to, responseElevation,
                activationRuleCount, maximum, tokens, filter);

            using var postgres = new Postgres(connectionString, log, consumer: "CaseKeyJournal");

            await postgres.PrepareAsync(sql, tokens, token).ConfigureAwait(false);

            var records = await postgres.ExecuteByOrderedParametersAsync(sql, tokens, token).ConfigureAwait(false);

            return records.Count == 0 ? 0 : Convert.ToInt32(records[0]["Count"], CultureInfo.InvariantCulture);
        }
    }
}