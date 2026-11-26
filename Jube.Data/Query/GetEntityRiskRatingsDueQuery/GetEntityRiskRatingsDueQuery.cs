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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;

namespace Jube.Data.Query.GetEntityRiskRatingsDueQuery
{
    public class GetEntityRiskRatingsDueQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<EntityRiskRating>> ExecuteAsync(DateTime now, int take,
            CancellationToken token = default)
        {
            const string sql = """
                SELECT c.* FROM "EntityRiskRating" c
                WHERE c."TenantRegistryId" = @tenant AND c."ReviewByDate" IS NOT NULL AND c."ReviewByDate" <= @now
                  AND NOT EXISTS (SELECT 1 FROM "EntityRiskRating" n
                                  WHERE n."TenantRegistryId" = c."TenantRegistryId" AND n."KeyName" = c."KeyName"
                                    AND n."KeyValue" = c."KeyValue" AND n."Version" > c."Version")
                ORDER BY c."ReviewByDate", c."Id" LIMIT @take
                """;

            return dbContext.QueryToListAsync<EntityRiskRating>(sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("now", now),
                new DataParameter("take", take));
        }
    }
}
