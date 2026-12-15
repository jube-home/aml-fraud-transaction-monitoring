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

namespace Jube.Data.Query.GetCaseAgentReplayResultsQuery
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetCaseAgentReplayResultsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT r."Id", r."CaseId", r."HumanOutcomeId", r."RecommendedOutcomeId", r."AsOfDate", r."Rationale",
                                          r."Evidence", r."DispositionId", r."DispositionUser", r."DispositionDate",
                                          c."CaseKey", c."CaseKeyValue", c."CreatedDate" AS "CaseCreatedDate", c."ClosedDate",
                                          c."ClosedUser", w."Name" AS "CaseWorkflowName",
                                          (SELECT COUNT(*)::int FROM "CaseAgentReplayResultNote" n
                                           WHERE n."CaseAgentReplayResultId" = r."Id") AS "Notes"
                                   FROM "CaseAgentReplayResult" r
                                   JOIN "CaseAgentReplay" p ON p."Guid" = r."ReplayGuid" AND p."TenantRegistryId" = @tenant
                                   JOIN "Case" c ON c."Id" = r."CaseId"
                                   JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND (w."Deleted" IS NULL OR w."Deleted" = 0)
                                   WHERE r."ReplayGuid" = @replay AND c."CaseWorkflowGuid" = ANY(@workflows)
                                   ORDER BY r."CaseId"
                                   """;

        public Task<List<GetCaseAgentReplayResultsQueryDto>> ExecuteAsync(Guid replayGuid, int tenantRegistryId,
            Guid[] workflowGuids, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetCaseAgentReplayResultsQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("replay", replayGuid),
                new DataParameter("workflows", workflowGuids));
        }
    }
}