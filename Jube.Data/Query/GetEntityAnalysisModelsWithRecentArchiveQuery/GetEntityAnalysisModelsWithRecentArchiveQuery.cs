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

namespace Jube.Data.Query.GetEntityAnalysisModelsWithRecentArchiveQuery
{
    public class GetEntityAnalysisModelsWithRecentArchiveQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT DISTINCT a."EntityAnalysisModelId" AS "ModelId", m."TenantRegistryId", m."Name"
                                   FROM "Archive" a
                                   JOIN "EntityAnalysisModel" m ON m."Id" = a."EntityAnalysisModelId"
                                       AND (m."Deleted" IS NULL OR m."Deleted" = 0) AND m."TenantRegistryId" IS NOT NULL
                                   WHERE a."ReferenceDate" >= @since
                                   """;

        public Task<List<GetEntityAnalysisModelsWithRecentArchiveQueryDto>> ExecuteAsync(DateTime since,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetEntityAnalysisModelsWithRecentArchiveQueryDto>(Sql, token,
                new DataParameter("since", since));
        }
    }
}