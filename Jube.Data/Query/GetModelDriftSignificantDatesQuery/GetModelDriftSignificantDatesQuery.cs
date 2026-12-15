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

namespace Jube.Data.Query.GetModelDriftSignificantDatesQuery
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetModelDriftSignificantDatesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH s AS (
                                       SELECT o."EntityAnalysisModelId", o."ModelGuid", o."ObservedDate"
                                       FROM "ModelDriftObservation" o
                                       WHERE o."TenantRegistryId" = @tenant AND (o."StatusId" = 3 OR o."FixedStatusId" = 3))
                                   SELECT m."Guid" AS "ModelGuid", max(s."ObservedDate") AS "ObservedDate"
                                   FROM s JOIN "EntityAnalysisModel" m ON m."Id" = s."EntityAnalysisModelId"
                                   GROUP BY m."Guid"
                                   UNION
                                   SELECT s."ModelGuid", max(s."ObservedDate")
                                   FROM s WHERE s."ModelGuid" IS NOT NULL
                                   GROUP BY s."ModelGuid"
                                   """;

        public Task<List<GetModelDriftSignificantDatesQueryDto>> ExecuteAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelDriftSignificantDatesQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId));
        }
    }
}