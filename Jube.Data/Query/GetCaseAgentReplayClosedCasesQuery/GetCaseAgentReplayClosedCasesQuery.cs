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

namespace Jube.Data.Query.GetCaseAgentReplayClosedCasesQuery
{
    public class GetCaseAgentReplayClosedCasesQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<ReplayCaseCandidate>> ExecuteAsync(DateTime from, DateTime to,
            Guid[] workflowGuids, int take, CancellationToken token = default)
        {
            const string sql = """
                               SELECT c."Id" AS "CaseId", c."CaseKey", c."CaseKeyValue", c."CreatedDate", c."CaseWorkflowGuid",
                                      m."Id" AS "EntityAnalysisModelId", s."OutcomeId" AS "HumanOutcomeId"
                               FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND (w."Deleted" IS NULL OR w."Deleted" = 0)
                               JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                                   AND (m."Deleted" IS NULL OR m."Deleted" = 0) AND m."TenantRegistryId" = @tenant
                               JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid"
                                   AND (s."Deleted" IS NULL OR s."Deleted" = 0)
                               WHERE c."ClosedStatusId" = 3 AND c."ClosedDate" >= @from AND c."ClosedDate" < @to
                                 AND c."CaseKey" IS NOT NULL AND c."CaseKeyValue" IS NOT NULL AND s."OutcomeId" IN (1, 2)
                                 AND c."CaseWorkflowGuid" = ANY(@workflows)
                               ORDER BY c."ClosedDate" DESC, c."Id" DESC
                               LIMIT @take
                               """;

            return dbContext.QueryToListAsync<ReplayCaseCandidate>(sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("from", from),
                new DataParameter("to", to), new DataParameter("workflows", workflowGuids),
                new DataParameter("take", take));
        }
    }
}