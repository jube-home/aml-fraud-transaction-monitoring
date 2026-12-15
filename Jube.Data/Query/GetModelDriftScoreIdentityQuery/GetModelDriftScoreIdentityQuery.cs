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

namespace Jube.Data.Query.GetModelDriftScoreIdentityQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class GetModelDriftScoreIdentityQuery(DbContext dbContext)
    {
        private const string Exhaustive = """
                                          SELECT 2::smallint AS "ModelKindId", x."Guid" AS "ModelGuid", x."Version" AS "ModelVersion",
                                                 15 AS "ApprovalKindId", x."Id" AS "ApprovalEntityId"
                                          FROM "ExhaustiveSearchInstance" x
                                          WHERE x."EntityAnalysisModelId" = @model AND x."Name" = @name AND (x."Deleted" IS NULL OR x."Deleted" = 0)
                                            AND x."Guid" IS NOT NULL
                                          ORDER BY x."Id" DESC LIMIT 1
                                          """;

        private const string AdvancedAnalytics = """
                                                 SELECT 3::smallint AS "ModelKindId", t."Guid" AS "ModelGuid", v."VersionNumber" AS "ModelVersion",
                                                        18 AS "ApprovalKindId", i."Id" AS "ApprovalEntityId"
                                                 FROM "AskJoobyAnalyticsTrainedModel" t
                                                 JOIN "AskJoobyAnalyticsInstance" i ON i."Id" = t."AskJoobyAnalyticsInstanceId" AND i."Deleted" = 0
                                                 LEFT JOIN "AskJoobyAnalyticsTrainedModelVersion" v ON v."Id" = t."ActiveVersionId"
                                                 WHERE i."EntityAnalysisModelId" = @model AND t."Deleted" = 0
                                                   AND coalesce(replace(t."Name", ' ', '_'), 'AdvancedAnalytics_' || t."Id") = @name
                                                 ORDER BY t."Id" DESC LIMIT 1
                                                 """;

        private const string HttpAdaptation = """
                                              SELECT 4::smallint AS "ModelKindId", h."Guid" AS "ModelGuid", h."Version" AS "ModelVersion",
                                                     14 AS "ApprovalKindId", h."Id" AS "ApprovalEntityId"
                                              FROM "EntityAnalysisModelHttpAdaptation" h
                                              WHERE h."EntityAnalysisModelId" = @model AND h."Name" = @name AND (h."Deleted" IS NULL OR h."Deleted" = 0)
                                              ORDER BY h."Id" DESC LIMIT 1
                                              """;

        private const string Model = """
                                     SELECT 1::smallint AS "ModelKindId", m."Guid" AS "ModelGuid", m."Version" AS "ModelVersion",
                                            1 AS "ApprovalKindId", m."Id" AS "ApprovalEntityId"
                                     FROM "EntityAnalysisModel" m
                                     WHERE m."Id" = @model
                                     """;

        private const string Approval = """
                                        SELECT p."EntityVersion" AS "ModelVersion", p."CreatedDate" AS "ApprovedDate"
                                        FROM "EntityApproval" p
                                        WHERE p."EntityApprovalKindId" = @kind AND p."EntityId" = @entity AND p."StateId" = 1 AND p."Deleted" = 0
                                        ORDER BY p."Id" DESC LIMIT 1
                                        """;

        public async Task<GetModelDriftScoreIdentityQueryDto> ExecuteAsync(int entityAnalysisModelId, short sourceId,
            string name, CancellationToken token = default)
        {
            var sql = sourceId switch
            {
                1 => Exhaustive,
                2 => AdvancedAnalytics,
                3 => HttpAdaptation,
                _ => Model
            };

            var identity = (await dbContext.QueryToListAsync<GetModelDriftScoreIdentityQueryDto>(sql, token,
                    new DataParameter("model", entityAnalysisModelId), new DataParameter("name", name))
                .ConfigureAwait(false)).FirstOrDefault();

            if (identity == null)
            {
                return null;
            }

            var approval = (await dbContext.QueryToListAsync<GetModelDriftScoreIdentityQueryApprovalDto>(Approval,
                    token, new DataParameter("kind", identity.ApprovalKindId),
                    new DataParameter("entity", identity.ApprovalEntityId))
                .ConfigureAwait(false)).FirstOrDefault();

            identity.ApprovedDate = approval?.ApprovedDate;

            if (sourceId != 2 && approval?.ModelVersion != null)
            {
                identity.ModelVersion = approval.ModelVersion;
            }

            return identity;
        }
    }
}