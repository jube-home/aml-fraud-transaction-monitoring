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

namespace Jube.Data.Query.GetCaseAgentReplayPriorOutcomesBeforeQuery
{
    public class GetCaseAgentReplayPriorOutcomesBeforeQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<ReplayPriorOutcome>> ExecuteAsync(string caseKey,
            string caseKeyValue, int excludeCaseId, DateTime asOf, CancellationToken token = default)
        {
            const string sql = """
                               SELECT s."OutcomeId" AS "OutcomeId", COUNT(*)::int AS "Cases"
                               FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND (w."Deleted" IS NULL OR w."Deleted" = 0)
                               JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId" AND m."TenantRegistryId" = @tenant
                               JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid"
                                   AND (s."Deleted" IS NULL OR s."Deleted" = 0)
                               WHERE c."CaseKey" = @key AND c."CaseKeyValue" = @value AND c."Id" <> @exclude
                                 AND c."ClosedStatusId" = 3 AND c."ClosedDate" <= @asof AND s."OutcomeId" IN (1, 2)
                               GROUP BY s."OutcomeId"
                               """;

            return dbContext.QueryToListAsync<ReplayPriorOutcome>(sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("key", caseKey),
                new DataParameter("value", caseKeyValue), new DataParameter("exclude", excludeCaseId),
                new DataParameter("asof", asOf));
        }
    }
}