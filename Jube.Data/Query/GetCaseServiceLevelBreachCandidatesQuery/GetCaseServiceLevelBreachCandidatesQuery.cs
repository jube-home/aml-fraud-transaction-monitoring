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

using Jube.Data.Context;
using Jube.Data.Repository;
using LinqToDB.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Data.Query.GetCaseServiceLevelBreachCandidatesQuery
{
    public class GetCaseServiceLevelBreachCandidatesQuery(DbContext dbContext)
    {
        private const string Select = """
                                      SELECT c."Id" AS "CaseId", c."CaseWorkflowGuid", c."LockedUser", m."TenantRegistryId"
                                      FROM "Case" c
                                      JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND (w."Deleted" IS NULL OR w."Deleted" = 0)
                                      JOIN "CaseWorkflowStatus" s ON s."Guid" = c."CaseWorkflowStatusGuid" AND (s."Deleted" IS NULL OR s."Deleted" = 0)
                                      JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
                                      WHERE c."ClosedStatusId" = 0
                                        AND m."TenantRegistryId" IS NOT NULL
                                        AND NOT EXISTS (SELECT 1 FROM "CaseServiceLevelBreach" b WHERE b."CaseId" = c."Id" AND b."DimensionId" = @dimension)
                                      """;

        private const string Utc = "(now() at time zone 'utc')";

        private static string Predicate(short dimension)
        {
            return dimension switch
            {
                CaseServiceLevelBreachRepository.FirstView => $"""
                                                               AND w."FirstViewTargetMinutes" IS NOT NULL
                                                               AND NOT EXISTS (SELECT 1 FROM "CaseEvent" e WHERE e."CaseId" = c."Id" AND e."CaseEventTypeId" IN (2, 4, 16))
                                                               AND c."CreatedDate" < {Utc} - make_interval(mins => w."FirstViewTargetMinutes")
                                                               """,
                CaseServiceLevelBreachRepository.Ownership => $"""
                                                               AND w."OwnershipTargetMinutes" IS NOT NULL
                                                               AND NOT EXISTS (SELECT 1 FROM "CaseEvent" e WHERE e."CaseId" = c."Id" AND e."CaseEventTypeId" IN (2, 3, 6, 14))
                                                               AND c."CreatedDate" < {Utc} - make_interval(mins => w."OwnershipTargetMinutes")
                                                               """,
                CaseServiceLevelBreachRepository.Resolution => $"""
                                                                AND w."ResolutionTargetMinutes" IS NOT NULL
                                                                AND c."CreatedDate" < {Utc} - make_interval(mins => w."ResolutionTargetMinutes")
                                                                """,
                CaseServiceLevelBreachRepository.StatusDwell => $"""
                                                                 AND s."MaxDwellMinutes" IS NOT NULL
                                                                 AND EXISTS (SELECT 1 FROM "CaseStatusTransition" t WHERE t."CaseId" = c."Id" AND t."ExitedDate" IS NULL
                                                                             AND t."EnteredDate" < {Utc} - make_interval(mins => s."MaxDwellMinutes"))
                                                                 """,
                _ => throw new ArgumentOutOfRangeException(nameof(dimension))
            };
        }

        public Task<List<GetCaseServiceLevelBreachCandidatesQueryDto>> ExecuteAsync(short dimension, int take,
            CancellationToken token = default)
        {
            var sql = $"{Select} {Predicate(dimension)} ORDER BY c.\"Id\" LIMIT {take}";

            return dbContext.QueryToListAsync<GetCaseServiceLevelBreachCandidatesQueryDto>(sql, token,
                new DataParameter("dimension", dimension));
        }
    }
}