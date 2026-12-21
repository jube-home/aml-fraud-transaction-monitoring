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
using Jube.Data.Repository.Models;
using LinqToDB.Data;

namespace Jube.Data.Query.GetEntityRiskRatingDueCountsQuery
{
    public class GetEntityRiskRatingDueCountsQuery(DbContext dbContext)
    {
        public Task<List<EntityRiskDueCount>> ExecuteAsync(DateTime now, CancellationToken token = default)
        {
            const string sql = """
                               SELECT c."TenantRegistryId", COUNT(*)::int AS "Due" FROM "EntityRiskRating" c
                               WHERE c."ReviewByDate" IS NOT NULL AND c."ReviewByDate" <= @now
                                 AND NOT EXISTS (SELECT 1 FROM "EntityRiskRating" n
                                                 WHERE n."TenantRegistryId" = c."TenantRegistryId" AND n."KeyName" = c."KeyName"
                                                   AND n."KeyValue" = c."KeyValue" AND n."Version" > c."Version")
                               GROUP BY c."TenantRegistryId"
                               """;

            return dbContext.QueryToListAsync<EntityRiskDueCount>(sql, token, new DataParameter("now", now));
        }
    }
}