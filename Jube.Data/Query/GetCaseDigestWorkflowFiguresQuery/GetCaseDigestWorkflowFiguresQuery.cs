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

namespace Jube.Data.Query.GetCaseDigestWorkflowFiguresQuery
{
    public class GetCaseDigestWorkflowFiguresQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT w."Guid" AS "WorkflowGuid", w."Name" AS "WorkflowName", m."TenantRegistryId",
                                       count(*) FILTER (WHERE c."ClosedStatusId" = 0) AS "Open",
                                       count(*) FILTER (WHERE c."ClosedStatusId" = 0 AND (c."Locked" IS NULL OR c."Locked" = 0)) AS "Unassigned",
                                       count(*) FILTER (WHERE c."ClosedStatusId" = 0
                                           AND EXISTS (SELECT 1 FROM "CaseServiceLevelBreach" b WHERE b."CaseId" = c."Id")) AS "Overdue",
                                       count(*) FILTER (WHERE c."ClosedStatusId" = 3 AND c."ClosedDate" >= @since) AS "Closed"
                                   FROM "CaseWorkflow" w
                                   JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                                       AND m."TenantRegistryId" IS NOT NULL AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                   LEFT JOIN "Case" c ON c."CaseWorkflowGuid" = w."Guid"
                                   WHERE (w."Deleted" IS NULL OR w."Deleted" = 0)
                                   GROUP BY w."Guid", w."Name", m."TenantRegistryId"
                                   HAVING count(*) FILTER (WHERE c."ClosedStatusId" = 0) > 0
                                       OR count(*) FILTER (WHERE c."ClosedStatusId" = 3 AND c."ClosedDate" >= @since) > 0
                                   """;

        public Task<List<GetCaseDigestWorkflowFiguresQueryDto>> ExecuteAsync(DateTime closedSince,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetCaseDigestWorkflowFiguresQueryDto>(Sql, token,
                new DataParameter("since", closedSince));
        }
    }
}