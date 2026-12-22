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

namespace Jube.Data.Query.GetEntityRiskEvidenceQuery
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;
    using LinqToDB.Data;

    public class GetEntityRiskEvidenceQuery(DbContext dbContext, int tenantRegistryId)
    {
        private const string SanctionSql = """
                                           SELECT count(DISTINCT k."EntityAnalysisModelInstanceEntryGuid")::integer AS "Matched",
                                                  count(DISTINCT k."EntityAnalysisModelInstanceEntryGuid") FILTER (WHERE NOT EXISTS (
                                                      SELECT 1 FROM "SanctionExemption" x
                                                      WHERE x."TenantRegistryId" = @tenant AND x."StateId" = 2
                                                        AND (x."ExpiryDate" IS NULL OR x."ExpiryDate" > @now)
                                                        AND x."SanctionEntrySourceId"::text = d.detail ->> 'source'
                                                        AND x."SanctionEntryReference" = d.detail ->> 'reference'))::integer AS "NotExempted"
                                           FROM "ArchiveKey" k
                                           JOIN "Archive" a ON a."EntityAnalysisModelInstanceEntryGuid" = k."EntityAnalysisModelInstanceEntryGuid"
                                           JOIN "EntityAnalysisModel" m ON m."Id" = a."EntityAnalysisModelId" AND m."TenantRegistryId" = @tenant
                                           CROSS JOIN LATERAL jsonb_each(CASE WHEN jsonb_typeof(a."Json" -> 'sanctionMatch') = 'object'
                                                                              THEN a."Json" -> 'sanctionMatch' ELSE '{}'::jsonb END) AS s
                                           CROSS JOIN LATERAL jsonb_array_elements(CASE WHEN jsonb_typeof(s.value) = 'array'
                                                                                        THEN s.value ELSE '[]'::jsonb END) AS d(detail)
                                           WHERE k."Key" = @name AND k."KeyValueString" = @value AND k."Deleted" = 0 AND a."ReferenceDate" >= @since
                                           """;

        public async Task<GetEntityRiskEvidenceQueryDto> ExecuteAsync(string keyName, string keyValue, DateTime now,
            CancellationToken token = default)
        {
            var since = now.AddDays(-365);

            var cases = dbContext.Case.Where(c => c.CaseKey == keyName && c.CaseKeyValue == keyValue
                                                                       && c.CaseWorkflow.EntityAnalysisModel
                                                                           .TenantRegistryId == tenantRegistryId);

            var closed = await (from c in cases
                    join s in dbContext.CaseWorkflowStatus on c.CaseWorkflowStatusGuid equals s.Guid
                    where c.ClosedStatusId == 3 && (s.Deleted == 0 || s.Deleted == null)
                                                && (s.OutcomeId == 1 || s.OutcomeId == 2)
                    select new { s.OutcomeId, c.ClosedDate })
                .ToListAsync(token).ConfigureAwait(false);

            var open = await cases.CountAsync(c => c.ClosedStatusId == 0 || c.ClosedStatusId == 1, token)
                .ConfigureAwait(false);

            var sanction = (await dbContext.QueryToListAsync<GetEntityRiskEvidenceQuerySanctionDto>(SanctionSql, token,
                    new DataParameter("tenant", tenantRegistryId), new DataParameter("name", keyName),
                    new DataParameter("value", keyValue), new DataParameter("now", now),
                    new DataParameter("since", since)).ConfigureAwait(false))
                .FirstOrDefault() ?? new GetEntityRiskEvidenceQuerySanctionDto();

            var confirmed = closed.Where(c => c.OutcomeId == 1).ToList();

            return new GetEntityRiskEvidenceQueryDto
            {
                ClosedCases = closed.Count,
                ConfirmedCases = confirmed.Count,
                ConfirmedWithinYear = confirmed.Count(c => c.ClosedDate >= since),
                NewestConfirmedDate = confirmed.Count == 0 ? null : confirmed.Max(c => c.ClosedDate),
                OpenCases = open,
                SanctionMatches = sanction.Matched,
                SanctionMatchesNotExempted = sanction.NotExempted
            };
        }
    }
}