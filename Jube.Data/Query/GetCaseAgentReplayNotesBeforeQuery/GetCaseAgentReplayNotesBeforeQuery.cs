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
using Jube.Dto.Options;
using LinqToDB.Data;

namespace Jube.Data.Query.GetCaseAgentReplayNotesBeforeQuery
{
    public class GetCaseAgentReplayNotesBeforeQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<ReplayNote>> ExecuteAsync(string caseKey, string caseKeyValue,
            DateTime asOf, int take, CancellationToken token = default)
        {
            const string sql = """
                               SELECT n."CreatedDate" AS "CreatedDate", n."Note" AS "Note"
                               FROM "CaseNote" n
                               WHERE n."CaseKey" = @key AND n."CaseKeyValue" = @value AND n."CreatedDate" <= @asof
                                 AND n."SourceId" <> @askJooby AND n."CreatedDate" IS NOT NULL
                                 AND EXISTS (SELECT 1 FROM "Case" c
                                             JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
                                                 AND (w."Deleted" IS NULL OR w."Deleted" = 0)
                                             JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                                             WHERE c."Id" = n."CaseId" AND m."TenantRegistryId" = @tenant)
                               ORDER BY n."CreatedDate"
                               LIMIT @take
                               """;

            return dbContext.QueryToListAsync<ReplayNote>(sql, token,
                new DataParameter("key", caseKey), new DataParameter("value", caseKeyValue),
                new DataParameter("asof", asOf), new DataParameter("askJooby", (int)CaseNoteSource.AskJooby),
                new DataParameter("tenant", tenantRegistryId), new DataParameter("take", take));
        }
    }
}