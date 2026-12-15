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

namespace Jube.Data.Query.GetCaseEntityTierOutcomesQuery
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetCaseEntityTierOutcomesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT count(*)::integer AS "Closed", count(*) FILTER (WHERE s."OutcomeId" = 1)::integer AS "Confirmed"
                                   FROM "Case" c
                                   JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid"
                                   WHERE c."CaseWorkflowGuid" = @workflow AND c."ClosedStatusId" = 3 AND s."OutcomeId" IN (1, 2)
                                     AND (s."Deleted" = 0 OR s."Deleted" IS NULL)
                                     AND (SELECT r."TierId" FROM "EntityRiskRating" r
                                          WHERE r."TenantRegistryId" = @tenant AND r."KeyName" = c."CaseKey"
                                            AND r."KeyValue" = c."CaseKeyValue" AND r."CreatedDate" <= c."CreatedDate"
                                          ORDER BY r."Version" DESC LIMIT 1) = @tier
                                   """;

        public async Task<GetCaseEntityTierOutcomesQueryDto> ExecuteAsync(int tenantRegistryId, Guid caseWorkflowGuid,
            short tierId, CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<GetCaseEntityTierOutcomesQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("workflow", caseWorkflowGuid),
                new DataParameter("tier", tierId)).ConfigureAwait(false);

            return rows.FirstOrDefault() ?? new GetCaseEntityTierOutcomesQueryDto();
        }
    }
}