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

using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetPreservationLargeOptionSizesQuery
{
    public class GetPreservationLargeOptionSizesQuery(DbContext dbContext, int tenantRegistryId)
    {
        public const string Statement = """
                                        SELECT
                                            (SELECT COUNT(*)
                                             FROM "ExhaustiveSearchInstanceData" d
                                                 JOIN "ExhaustiveSearchInstance" i ON i."Id" = d."ExhaustiveSearchInstanceId"
                                                 JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId"
                                             WHERE m."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(m."Deleted", 0) = 0
                                               AND COALESCE(i."Deleted", 0) = 0
                                               AND COALESCE(d."Deleted", 0) = 0) AS "TrainingDataRows",
                                            (SELECT COALESCE(SUM(COALESCE(CARDINALITY(d."Independent"), 0)), 0)
                                             FROM "ExhaustiveSearchInstanceData" d
                                                 JOIN "ExhaustiveSearchInstance" i ON i."Id" = d."ExhaustiveSearchInstanceId"
                                                 JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId"
                                             WHERE m."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(m."Deleted", 0) = 0
                                               AND COALESCE(i."Deleted", 0) = 0
                                               AND COALESCE(d."Deleted", 0) = 0) AS "TrainingDataValues",
                                            (SELECT COUNT(*)
                                             FROM "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" p
                                                 JOIN "ExhaustiveSearchInstanceTrialInstance" t ON t."Id" = p."ExhaustiveSearchInstanceTrialInstanceId"
                                                 JOIN "ExhaustiveSearchInstance" i ON i."Id" = t."ExhaustiveSearchInstanceId"
                                                 JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId"
                                             WHERE m."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(m."Deleted", 0) = 0
                                               AND COALESCE(i."Deleted", 0) = 0
                                               AND COALESCE(t."Deleted", 0) = 0
                                               AND COALESCE(p."Deleted", 0) = 0) AS "PredictedActualRows",
                                            (SELECT COUNT(*)
                                             FROM "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue" v
                                                 JOIN "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" p ON p."Id" = v."ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId"
                                                 JOIN "ExhaustiveSearchInstanceTrialInstance" t ON t."Id" = p."ExhaustiveSearchInstanceTrialInstanceId"
                                                 JOIN "ExhaustiveSearchInstance" i ON i."Id" = t."ExhaustiveSearchInstanceId"
                                                 JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId"
                                             WHERE m."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(m."Deleted", 0) = 0
                                               AND COALESCE(i."Deleted", 0) = 0
                                               AND COALESCE(t."Deleted", 0) = 0
                                               AND COALESCE(p."Deleted", 0) = 0
                                               AND COALESCE(v."Deleted", 0) = 0) AS "PredictedActualVariableValueRows",
                                            (SELECT COALESCE(SUM(OCTET_LENGTH(f."Content")), 0)
                                             FROM "ExhaustiveInstanceDatasetUploadFile" f
                                                 JOIN "ExhaustiveInstanceDatasetUpload" u ON u."Id" = f."ExhaustiveInstanceDatasetUploadId"
                                             WHERE u."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(u."Deleted", 0) = 0
                                               AND COALESCE(f."Deleted", 0) = 0) AS "UploadContentBytes",
                                            (SELECT COUNT(*)
                                             FROM "ExhaustiveInstanceDatasetUploadFile" f
                                                 JOIN "ExhaustiveInstanceDatasetUpload" u ON u."Id" = f."ExhaustiveInstanceDatasetUploadId"
                                             WHERE u."TenantRegistryId" = @TenantRegistryId
                                               AND COALESCE(u."Deleted", 0) = 0
                                               AND COALESCE(f."Deleted", 0) = 0
                                               AND OCTET_LENGTH(f."Content") > 0) AS "UploadContentFiles",
                                            (SELECT COUNT(*) FROM (
                                                SELECT "Id" FROM "ExhaustiveInstanceCsv" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1
                                                UNION ALL
                                                SELECT "Id" FROM "ExhaustiveInstanceJson" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1) d) AS "DatasetCount",
                                            (SELECT COALESCE(SUM(d."RowCount"), 0) FROM (
                                                SELECT "RowCount" FROM "ExhaustiveInstanceCsv" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1
                                                UNION ALL
                                                SELECT "RowCount" FROM "ExhaustiveInstanceJson" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1) d) AS "DatasetRows",
                                            (SELECT COALESCE(SUM(d."SizeBytes"), 0) FROM (
                                                SELECT "SizeBytes" FROM "ExhaustiveInstanceCsv" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1
                                                UNION ALL
                                                SELECT "SizeBytes" FROM "ExhaustiveInstanceJson" WHERE "TenantRegistryId" = @TenantRegistryId AND COALESCE("Deleted", 0) = 0 AND "StatusId" = 1) d) AS "DatasetBytes"
                                        """;

        public async Task<GetPreservationLargeOptionSizesQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            var rows = await new CommandInfo(dbContext, Statement,
                    new DataParameter("TenantRegistryId", tenantRegistryId, DataType.Int32))
                .QueryToListAsync<GetPreservationLargeOptionSizesQueryDto>(token).ConfigureAwait(false);

            return rows.Count == 0 ? new GetPreservationLargeOptionSizesQueryDto() : rows[0];
        }
    }
}
