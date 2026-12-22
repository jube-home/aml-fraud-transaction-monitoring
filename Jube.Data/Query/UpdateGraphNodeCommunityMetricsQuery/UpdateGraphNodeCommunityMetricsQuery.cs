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

namespace Jube.Data.Query.UpdateGraphNodeCommunityMetricsQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphNodeCommunityMetricsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphNode" n SET
                                       "ComponentId" = u."Component", "ComponentSize" = u."ComponentSize", "CommunityId" = u."Community",
                                       "CoreNumber" = u."Core", "PageRank" = u."PageRank", "HubScore" = u."Hub", "AuthorityScore" = u."Authority",
                                       "ClusteringCoefficient" = u."Clustering", "ComputedDate" = @now
                                   FROM unnest(@ids::bigint[], @components::bigint[], @sizes::integer[], @communities::bigint[], @cores::integer[],
                                               @pageranks::double precision[], @hubs::double precision[], @authorities::double precision[],
                                               @clusterings::double precision[])
                                        AS u("Id", "Component", "ComponentSize", "Community", "Core", "PageRank", "Hub", "Authority", "Clustering")
                                   WHERE n."Id" = u."Id" AND n."TenantRegistryId" = @tenant
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, DateTime computedDate, long[] ids, long[] components,
            int[] sizes, long?[] communities, int[] cores, double[] pageranks, double[] hubs, double[] authorities,
            double[] clusterings, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("now", computedDate, DataType.DateTime2),
                new DataParameter("ids", ids),
                new DataParameter("components", components),
                new DataParameter("sizes", sizes),
                new DataParameter("communities", communities),
                new DataParameter("cores", cores),
                new DataParameter("pageranks", pageranks),
                new DataParameter("hubs", hubs),
                new DataParameter("authorities", authorities),
                new DataParameter("clusterings", clusterings));
        }
    }
}