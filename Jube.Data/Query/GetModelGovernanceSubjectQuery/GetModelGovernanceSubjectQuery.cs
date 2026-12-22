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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelGovernanceSubjectQuery
{
    public class GetModelGovernanceSubjectQuery(DbContext dbContext)
    {
        private const string Entity = """
                                      SELECT m."Id" AS "EntityAnalysisModelId", m."Guid" AS "EntityAnalysisModelGuid", m."Name" AS "Name", m."Id" AS "EntityId",
                                             NULL::text AS "ScoreName", NULL::double precision AS "Score", NULL::integer AS "Models", NULL::timestamp AS "CompletedDate",
                                             1 AS "ApprovalKindId", m."Id" AS "ApprovalEntityId", m."Version" AS "Version",
                                             NULL::text AS "MetricsJson", NULL::text AS "CalibratorJson"
                                      FROM "EntityAnalysisModel" m
                                      WHERE m."Guid" = @guid AND m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                      """;

        private const string Exhaustive = """
                                          SELECT e."EntityAnalysisModelId", m."Guid" AS "EntityAnalysisModelGuid", e."Name", e."Id" AS "EntityId",
                                                 e."Name" AS "ScoreName", e."Score", e."Models", e."CompletedDate",
                                                 15 AS "ApprovalKindId", e."Id" AS "ApprovalEntityId", e."Version" AS "Version",
                                                 NULL::text AS "MetricsJson", NULL::text AS "CalibratorJson"
                                          FROM "ExhaustiveSearchInstance" e
                                          JOIN "EntityAnalysisModel" m ON m."Id" = e."EntityAnalysisModelId"
                                          WHERE e."Guid" = @guid AND m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                            AND (e."Deleted" IS NULL OR e."Deleted" = 0)
                                          """;

        private const string AdvancedAnalytics = """
                                                 SELECT m."Id" AS "EntityAnalysisModelId", m."Guid" AS "EntityAnalysisModelGuid",
                                                        coalesce(t."Name", 'AdvancedAnalytics_' || t."Id") AS "Name", t."Id" AS "EntityId",
                                                        coalesce(replace(t."Name", ' ', '_'), 'AdvancedAnalytics_' || t."Id") AS "ScoreName", NULL::double precision AS "Score", NULL::integer AS "Models", NULL::timestamp AS "CompletedDate",
                                                        18 AS "ApprovalKindId", i."Id" AS "ApprovalEntityId", v."VersionNumber" AS "Version",
                                                        v."MetricsJson", v."CalibratorJson"
                                                 FROM "AskJoobyAnalyticsTrainedModel" t
                                                 JOIN "AskJoobyAnalyticsInstance" i ON i."Id" = t."AskJoobyAnalyticsInstanceId" AND i."Deleted" = 0
                                                 LEFT JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId" AND m."TenantRegistryId" = @tenant
                                                     AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                                 LEFT JOIN "AskJoobyAnalyticsTrainedModelVersion" v ON v."Id" = t."ActiveVersionId"
                                                 WHERE t."Guid" = @guid AND t."TenantRegistryId" = @tenant AND t."Deleted" = 0
                                                   AND (i."EntityAnalysisModelId" IS NULL OR m."Id" IS NOT NULL)
                                                 """;

        private const string HttpAdaptation = """
                                              SELECT h."EntityAnalysisModelId", m."Guid" AS "EntityAnalysisModelGuid", h."Name", h."Id" AS "EntityId",
                                                     h."Name" AS "ScoreName", NULL::double precision AS "Score", NULL::integer AS "Models", NULL::timestamp AS "CompletedDate",
                                                     14 AS "ApprovalKindId", h."Id" AS "ApprovalEntityId", h."Version" AS "Version",
                                                     NULL::text AS "MetricsJson", NULL::text AS "CalibratorJson"
                                              FROM "EntityAnalysisModelHttpAdaptation" h
                                              JOIN "EntityAnalysisModel" m ON m."Id" = h."EntityAnalysisModelId"
                                              WHERE h."Guid" = @guid AND m."TenantRegistryId" = @tenant AND (m."Deleted" IS NULL OR m."Deleted" = 0)
                                                AND (h."Deleted" IS NULL OR h."Deleted" = 0)
                                              """;

        public async Task<GetModelGovernanceSubjectQueryDto> ExecuteAsync(int tenantRegistryId, short kindId,
            Guid modelGuid, CancellationToken token = default)
        {
            var sql = kindId switch
            {
                1 => Entity,
                2 => Exhaustive,
                3 => AdvancedAnalytics,
                _ => HttpAdaptation
            };

            var rows = await dbContext.QueryToListAsync<GetModelGovernanceSubjectQueryDto>(sql, token,
                    new DataParameter("tenant", tenantRegistryId), new DataParameter("guid", modelGuid))
                .ConfigureAwait(false);

            return rows.FirstOrDefault();
        }
    }
}