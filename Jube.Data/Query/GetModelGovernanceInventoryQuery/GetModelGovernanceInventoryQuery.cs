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

namespace Jube.Data.Query.GetModelGovernanceInventoryQuery
{
    public class GetModelGovernanceInventoryQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT 1::smallint AS "KindId", m."Guid" AS "ModelGuid", m."Name" AS "Name", m."Guid" AS "ParentModelGuid", m."Id" AS "ParentModelId",
                                          a."CreatedDate" AS "LastApprovedDate", a."CreatedUser" AS "LastApprovedUser"
                                   FROM "EntityAnalysisModel" m
                                   LEFT JOIN LATERAL (SELECT p."CreatedDate", p."CreatedUser" FROM "EntityApproval" p
                                       WHERE p."EntityApprovalKindId" = 1 AND p."EntityId" = m."Id" AND p."StateId" = 1 AND p."Deleted" = 0
                                         AND p."TenantRegistryId" = @tenant
                                       ORDER BY p."Id" DESC LIMIT 1) a ON true
                                   WHERE m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                   UNION ALL
                                   SELECT 2::smallint, e."Guid", e."Name", m."Guid", m."Id", a."CreatedDate", a."CreatedUser"
                                   FROM "ExhaustiveSearchInstance" e
                                   JOIN "EntityAnalysisModel" m ON m."Id" = e."EntityAnalysisModelId"
                                   LEFT JOIN LATERAL (SELECT p."CreatedDate", p."CreatedUser" FROM "EntityApproval" p
                                       WHERE p."EntityApprovalKindId" = 15 AND p."EntityId" = e."Id" AND p."StateId" = 1 AND p."Deleted" = 0
                                         AND p."TenantRegistryId" = @tenant
                                       ORDER BY p."Id" DESC LIMIT 1) a ON true
                                   WHERE m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                     AND (e."Deleted" IS NULL OR e."Deleted" = 0) AND e."Guid" IS NOT NULL
                                   UNION ALL
                                   SELECT 3::smallint, t."Guid", coalesce(t."Name", 'AdvancedAnalytics_' || t."Id"), m."Guid", m."Id", a."CreatedDate", a."CreatedUser"
                                   FROM "AskJoobyAnalyticsTrainedModel" t
                                   JOIN "AskJoobyAnalyticsInstance" i ON i."Id" = t."AskJoobyAnalyticsInstanceId" AND i."Deleted" = 0
                                   LEFT JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId" AND m."TenantRegistryId" = @tenant
                                       AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                   LEFT JOIN LATERAL (SELECT p."CreatedDate", p."CreatedUser" FROM "EntityApproval" p
                                       WHERE p."EntityApprovalKindId" = 18 AND p."EntityId" = i."Id" AND p."StateId" = 1 AND p."Deleted" = 0
                                         AND p."TenantRegistryId" = @tenant
                                       ORDER BY p."Id" DESC LIMIT 1) a ON true
                                   WHERE t."TenantRegistryId" = @tenant AND t."Deleted" = 0 AND (i."EntityAnalysisModelId" IS NULL OR m."Id" IS NOT NULL)
                                   UNION ALL
                                   SELECT 4::smallint, h."Guid", h."Name", m."Guid", m."Id", a."CreatedDate", a."CreatedUser"
                                   FROM "EntityAnalysisModelHttpAdaptation" h
                                   JOIN "EntityAnalysisModel" m ON m."Id" = h."EntityAnalysisModelId"
                                   LEFT JOIN LATERAL (SELECT p."CreatedDate", p."CreatedUser" FROM "EntityApproval" p
                                       WHERE p."EntityApprovalKindId" = 14 AND p."EntityId" = h."Id" AND p."StateId" = 1 AND p."Deleted" = 0
                                         AND p."TenantRegistryId" = @tenant
                                       ORDER BY p."Id" DESC LIMIT 1) a ON true
                                   WHERE m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0) AND (h."Deleted" IS NULL OR h."Deleted" = 0)
                                   ORDER BY 1, 3
                                   """;

        public Task<List<GetModelGovernanceInventoryQueryDto>> ExecuteAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelGovernanceInventoryQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId));
        }
    }
}