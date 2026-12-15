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

namespace Jube.Data.Query.GetCaseKeyJournalMatchQuery
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyLookup;
    using GetCaseKeyJournalRowsQuery;
    using log4net;
    using Reporting;

    public class GetCaseKeyJournalMatchQuery(string connectionString, ILog log)
    {
        public async Task<List<GetCaseKeyJournalMatchQueryDto>> ExecuteAsync(int entityAnalysisModelId, string user,
            ArchiveKeyPredicate key, DateTime from, DateTime to, double responseElevation, int activationRuleCount,
            long beforeId, int pageSize, Func<List<object>, string> filter = null, CancellationToken token = default)
        {
            var tokens = new List<object> { entityAnalysisModelId, user };
            var sql = "select a.\"Id\", a.\"EntityAnalysisModelInstanceEntryGuid\" " +
                      ArchiveKeyLookupSql.Scope(key, tokens) +
                      GetCaseKeyJournalRowsQuery.FilterPredicate(filter, tokens) +
                      GetCaseKeyJournalRowsQuery.WindowPredicate(tokens, from, to, responseElevation,
                          activationRuleCount);

            tokens.Add(beforeId);
            sql += $"and a.\"Id\" < (@{tokens.Count}) ";
            tokens.Add(pageSize);
            sql += $"order by a.\"Id\" desc limit (@{tokens.Count})";

            using var postgres = new Postgres(connectionString, log, consumer: "CaseKeyJournal");

            await postgres.PrepareAsync(sql, tokens, token).ConfigureAwait(false);

            var records = await postgres.ExecuteByOrderedParametersAsync(sql, tokens, token).ConfigureAwait(false);

            return
            [
                .. records.Select(record => new GetCaseKeyJournalMatchQueryDto
                {
                    Id = Convert.ToInt64(record["Id"], CultureInfo.InvariantCulture),
                    EntityAnalysisModelInstanceEntryGuid = (Guid)record["EntityAnalysisModelInstanceEntryGuid"]
                })
            ];
        }
    }
}