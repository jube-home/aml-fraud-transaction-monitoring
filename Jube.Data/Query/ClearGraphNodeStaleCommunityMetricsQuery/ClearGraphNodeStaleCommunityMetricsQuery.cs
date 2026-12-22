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

namespace Jube.Data.Query.ClearGraphNodeStaleCommunityMetricsQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class ClearGraphNodeStaleCommunityMetricsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphNode" SET "ComponentId" = NULL, "ComponentSize" = NULL, "CommunityId" = NULL, "CoreNumber" = NULL,
                                       "PageRank" = NULL, "HubScore" = NULL, "AuthorityScore" = NULL, "ClusteringCoefficient" = NULL
                                   WHERE "TenantRegistryId" = @tenant AND ("ComputedDate" IS NULL OR "ComputedDate" < @now)
                                     AND ("CommunityId" IS NOT NULL OR "ComponentId" IS NOT NULL OR "PageRank" IS NOT NULL OR "CoreNumber" IS NOT NULL)
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, DateTime computedBefore,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("now", computedBefore, DataType.DateTime2));
        }
    }
}