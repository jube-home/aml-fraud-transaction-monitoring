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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelDriftScoreNamesQuery
{
    public class GetModelDriftScoreNamesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT DISTINCT jsonb_object_keys(r."Json" -> @facet)
                                   FROM (SELECT a."Json" FROM "Archive" a
                                         WHERE a."EntityAnalysisModelId" = @model AND a."ReferenceDate" >= @since
                                           AND jsonb_typeof(a."Json" -> @facet) = 'object'
                                         ORDER BY a."Id" DESC LIMIT 2000) r
                                   """;

        public Task<List<string>> ExecuteAsync(int entityAnalysisModelId, short sourceId, DateTime since,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<string>(Sql, token,
                new DataParameter("facet", ModelDriftFacet.Of(sourceId)),
                new DataParameter("model", entityAnalysisModelId),
                new DataParameter("since", since));
        }
    }
}