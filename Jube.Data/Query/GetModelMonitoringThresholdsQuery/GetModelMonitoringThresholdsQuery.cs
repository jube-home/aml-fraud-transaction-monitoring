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

namespace Jube.Data.Query.GetModelMonitoringThresholdsQuery
{
    public class GetModelMonitoringThresholdsQuery(DbContext dbContext)
    {
        public const double Default = 0.5;

        private const string Sql = """
                                   SELECT s."SourceId", s."KindId", s."ModelGuid", s."ScoreName", s."MonitoringThreshold", s."EntityId",
                                          s."EntityAnalysisModelId"
                                   FROM (
                                       SELECT 1::smallint AS "SourceId", 2::smallint AS "KindId", e."Guid" AS "ModelGuid",
                                              coalesce(replace(e."Name", ' ', '_'), 'Exhaustive_' || e."Id") AS "ScoreName",
                                              coalesce(e."MonitoringThreshold", 0.5) AS "MonitoringThreshold", e."Id" AS "EntityId",
                                              e."EntityAnalysisModelId"
                                       FROM "ExhaustiveSearchInstance" e
                                       WHERE e."EntityAnalysisModelId" = @model AND (e."Deleted" IS NULL OR e."Deleted" = 0)
                                         AND e."Guid" IS NOT NULL
                                       UNION ALL
                                       SELECT 2::smallint, 3::smallint, t."Guid", coalesce(replace(t."Name", ' ', '_'), 'AdvancedAnalytics_' || t."Id"),
                                              coalesce(i."MonitoringThreshold", 0.5), i."Id", i."EntityAnalysisModelId"
                                       FROM "AskJoobyAnalyticsTrainedModel" t
                                       JOIN "AskJoobyAnalyticsInstance" i ON i."Id" = t."AskJoobyAnalyticsInstanceId" AND i."Deleted" = 0
                                       WHERE i."EntityAnalysisModelId" = @model AND t."TenantRegistryId" = @tenant AND t."Deleted" = 0
                                       UNION ALL
                                       SELECT 3::smallint, 4::smallint, h."Guid",
                                              coalesce(replace(h."Name", ' ', '_'), 'Adaptation_' || h."Id"),
                                              coalesce(h."MonitoringThreshold", 0.5), h."Id", h."EntityAnalysisModelId"
                                       FROM "EntityAnalysisModelHttpAdaptation" h
                                       WHERE h."EntityAnalysisModelId" = @model AND (h."Deleted" IS NULL OR h."Deleted" = 0)
                                   ) s
                                   ORDER BY 1, 4
                                   """;

        public Task<List<GetModelMonitoringThresholdsQueryDto>> ExecuteAsync(int tenantRegistryId,
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelMonitoringThresholdsQueryDto>(Sql, token,
                new DataParameter("tenant", tenantRegistryId), new DataParameter("model", entityAnalysisModelId));
        }
    }
}