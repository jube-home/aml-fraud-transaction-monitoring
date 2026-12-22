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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelDriftRuleNamesQuery
{
    public class GetModelDriftRuleNamesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT r."Name"
                                   FROM "EntityAnalysisModelActivationRule" r
                                   WHERE r."EntityAnalysisModelId" = @model AND r."Active" = 1 AND (r."Deleted" IS NULL OR r."Deleted" = 0)
                                     AND r."Name" IS NOT NULL
                                   ORDER BY r."Name"
                                   LIMIT 500
                                   """;

        public Task<List<string>> ExecuteAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<string>(Sql, token, new DataParameter("model", entityAnalysisModelId));
        }
    }
}