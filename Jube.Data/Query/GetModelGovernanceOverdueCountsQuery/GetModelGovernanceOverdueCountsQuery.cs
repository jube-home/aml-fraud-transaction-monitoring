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

namespace Jube.Data.Query.GetModelGovernanceOverdueCountsQuery
{
    public class GetModelGovernanceOverdueCountsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH current AS (
                                       SELECT DISTINCT ON (r."TenantRegistryId", r."KindId", r."ModelGuid")
                                              r."TenantRegistryId", r."KindId", r."ModelGuid", r."NextReviewDate",
                                              r."OwnerUser"
                                       FROM "ModelGovernanceRecord" r
                                       ORDER BY r."TenantRegistryId", r."KindId", r."ModelGuid", r."Version" DESC),
                                   models AS (
                                       SELECT 1 AS "KindId", m."Guid" FROM "EntityAnalysisModel" m WHERE (m."Deleted" IS NULL OR m."Deleted" = 0)
                                       UNION ALL
                                       SELECT 2, e."Guid" FROM "ExhaustiveSearchInstance" e WHERE (e."Deleted" IS NULL OR e."Deleted" = 0)
                                       UNION ALL
                                       SELECT 3, t."Guid" FROM "AskJoobyAnalyticsTrainedModel" t WHERE t."Deleted" = 0
                                       UNION ALL
                                       SELECT 4, h."Guid" FROM "EntityAnalysisModelHttpAdaptation" h WHERE (h."Deleted" IS NULL OR h."Deleted" = 0))
                                   SELECT c."TenantRegistryId", c."OwnerUser", count(*)::integer AS "Overdue"
                                   FROM current c
                                   JOIN models m ON m."KindId" = c."KindId" AND m."Guid" = c."ModelGuid"
                                   WHERE c."NextReviewDate" < @now
                                   GROUP BY c."TenantRegistryId", c."OwnerUser"
                                   """;

        public Task<List<GetModelGovernanceOverdueCountsQueryDto>> ExecuteAsync(DateTime now,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelGovernanceOverdueCountsQueryDto>(Sql, token,
                new DataParameter("now", DateTime.SpecifyKind(now, DateTimeKind.Unspecified)));
        }
    }
}