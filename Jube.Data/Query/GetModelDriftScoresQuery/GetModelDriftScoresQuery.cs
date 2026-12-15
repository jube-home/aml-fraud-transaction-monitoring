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
using Jube.Data.Helpers;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelDriftScoresQuery
{
    public class GetModelDriftScoresQuery(DbContext dbContext)
    {
        private const string Numeric = "'^-?[0-9]+(\\.[0-9]+)?([eE][-+]?[0-9]+)?$'";

        public Task<List<double>> ExecuteAsync(int entityAnalysisModelId, short sourceId,
            IReadOnlyCollection<string> names, DateTime from, DateTime to, int maximum,
            CancellationToken token = default)
        {
            var value = sourceId switch
            {
                3 =>
                    """(SELECT a."Json" -> @facet -> n ->> 'value' FROM unnest(@names) n WHERE a."Json" -> @facet -> n IS NOT NULL LIMIT 1)""",
                4 => """a."ResponseElevation"::text""",
                5 =>
                    """coalesce((SELECT 1 FROM unnest(@names) n WHERE jsonb_exists(a."Json" -> @facet, n) LIMIT 1), 0)::text""",
                _ =>
                    """(SELECT a."Json" -> @facet ->> n FROM unnest(@names) n WHERE a."Json" -> @facet ->> n IS NOT NULL LIMIT 1)"""
            };

            var sql = $"""
                       SELECT s.value::double precision
                       FROM (SELECT a."Id", {value} AS value
                             FROM "Archive" a
                             WHERE a."EntityAnalysisModelId" = @model AND a."ReferenceDate" >= @from
                               AND a."ReferenceDate" < @to) s
                       WHERE s.value ~ {Numeric}
                       ORDER BY s."Id" DESC
                       LIMIT @maximum
                       """;

            return dbContext.QueryToListAsync<double>(sql, token,
                new DataParameter("facet", ModelDriftFacet.Of(sourceId)),
                new DataParameter("names", names.ToArray()),
                new DataParameter("model", entityAnalysisModelId),
                new DataParameter("from", from),
                new DataParameter("to", to),
                new DataParameter("maximum", maximum));
        }
    }
}