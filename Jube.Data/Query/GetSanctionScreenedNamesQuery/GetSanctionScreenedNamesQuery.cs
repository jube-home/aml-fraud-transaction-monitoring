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
using LinqToDB.Data;

namespace Jube.Data.Query.GetSanctionScreenedNamesQuery
{
    public class GetSanctionScreenedNamesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT DISTINCT a."Json" -> 'payload' ->> @field AS name
                                   FROM "Archive" a
                                   WHERE a."EntityAnalysisModelId" = @model
                                     AND a."ReferenceDate" >= @since
                                     AND a."Json" -> 'payload' ->> @field IS NOT NULL
                                   LIMIT @maximum
                                   """;

        public Task<List<string>> ExecuteAsync(int entityAnalysisModelId, string field, DateTime since,
            int maximum, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<string>(Sql, token,
                new DataParameter("field", field),
                new DataParameter("model", entityAnalysisModelId),
                new DataParameter("since", since),
                new DataParameter("maximum", maximum));
        }
    }
}