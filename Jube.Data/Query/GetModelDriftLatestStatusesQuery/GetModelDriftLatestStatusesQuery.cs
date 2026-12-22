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

namespace Jube.Data.Query.GetModelDriftLatestStatusesQuery
{
    public class GetModelDriftLatestStatusesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT DISTINCT ON (o."EntityAnalysisModelId", o."SourceId", o."ScoreName")
                                          m."Guid" AS "EntityAnalysisModelGuid", o."ModelGuid", o."StatusId", o."FixedStatusId"
                                   FROM "ModelDriftObservation" o
                                   JOIN "EntityAnalysisModel" m ON m."Id" = o."EntityAnalysisModelId"
                                   WHERE o."TenantRegistryId" = @tenant
                                   ORDER BY o."EntityAnalysisModelId", o."SourceId", o."ScoreName", o."ObservedDate" DESC, o."Id" DESC
                                   """;

        public Task<List<GetModelDriftLatestStatusesQueryDto>> ExecuteAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelDriftLatestStatusesQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId));
        }
    }
}