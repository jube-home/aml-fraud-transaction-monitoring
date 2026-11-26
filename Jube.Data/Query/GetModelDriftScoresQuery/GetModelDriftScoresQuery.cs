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

namespace Jube.Data.Query.GetModelDriftScoresQuery
{
    public class GetModelDriftScoresQuery(DbContext dbContext)
    {
        private const string Sql = """
            SELECT (a."Json" -> @facet ->> @name)::double precision
            FROM "Archive" a
            WHERE a."EntityAnalysisModelId" = @model AND a."ReferenceDate" >= @from AND a."ReferenceDate" < @to
              AND a."Json" -> @facet ->> @name ~ '^-?[0-9]+(\.[0-9]+)?([eE][-+]?[0-9]+)?$'
            ORDER BY a."Id" DESC
            LIMIT @maximum
            """;

        public Task<List<double>> ExecuteAsync(int entityAnalysisModelId, short sourceId, string name, DateTime from,
            DateTime to, int maximum, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<double>(Sql, token,
                new DataParameter("facet", ModelDriftFacet.Of(sourceId)),
                new DataParameter("name", name),
                new DataParameter("model", entityAnalysisModelId),
                new DataParameter("from", from),
                new DataParameter("to", to),
                new DataParameter("maximum", maximum));
        }
    }
}
