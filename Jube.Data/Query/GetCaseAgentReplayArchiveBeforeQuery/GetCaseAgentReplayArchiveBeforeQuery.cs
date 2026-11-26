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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Query.GetCaseAgentReplayArchiveBeforeQuery
{
    public class GetCaseAgentReplayArchiveBeforeQuery(DbContext dbContext)
    {
        public Task<List<ReplayArchiveRow>> ExecuteAsync(int entityAnalysisModelId, ArchiveKeyPredicate key,
            DateTime asOf, int take, CancellationToken token = default)
        {
            var parameters = new List<DataParameter>
            {
                new("model", entityAnalysisModelId), new("asof", asOf), new("take", take)
            };

            var sql = ArchiveKeyLookupSql.Select + ArchiveKeyLookupSql.From(key, v =>
            {
                parameters.Add(new DataParameter($"p{parameters.Count}", v));

                return $"@p{parameters.Count - 1}";
            }) + " and a.\"EntityAnalysisModelId\" = @model and a.\"ReferenceDate\" <= @asof" +
                      " order by a.\"ReferenceDate\" desc, a.\"Id\" desc limit @take";

            return dbContext.QueryToListAsync<ReplayArchiveRow>(sql, token, parameters.ToArray());
        }
    }
}
