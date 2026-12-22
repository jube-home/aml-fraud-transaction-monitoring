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

namespace Jube.Data.Query.UpdateGraphNodeHubNeighbourCountQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphNodeHubNeighbourCountQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH touching AS (
                                       SELECT e."FromNodeId" AS "Node", e."ToHub" AS "OtherHub" FROM "GraphEdge" e WHERE e."TenantRegistryId" = @tenant AND e."Restricted" = 0
                                       UNION ALL
                                       SELECT e."ToNodeId", e."FromHub" FROM "GraphEdge" e WHERE e."TenantRegistryId" = @tenant AND e."Restricted" = 0
                                   ), counts AS (SELECT t."Node", COUNT(*) FILTER (WHERE t."OtherHub" = 1)::integer AS "Hubs" FROM touching t GROUP BY t."Node")
                                   UPDATE "GraphNode" n SET "HubNeighbourCount" = COALESCE(c."Hubs", 0)
                                   FROM "GraphNode" g LEFT JOIN counts c ON c."Node" = g."Id"
                                   WHERE n."Id" = g."Id" AND n."TenantRegistryId" = @tenant AND n."HubNeighbourCount" <> COALESCE(c."Hubs", 0)
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32));
        }
    }
}