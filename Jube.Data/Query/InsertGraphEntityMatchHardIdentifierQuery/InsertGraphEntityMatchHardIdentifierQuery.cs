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

namespace Jube.Data.Query.InsertGraphEntityMatchHardIdentifierQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Data;

    public class InsertGraphEntityMatchHardIdentifierQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   INSERT INTO "GraphEntityMatch" ("TenantRegistryId","NodeIdA","NodeIdB","SourceId","Posterior","Evidence",
                                       "DecisionId","CreatedDate")
                                   SELECT @tenant, LEAST(a."FromNodeId", b."FromNodeId"), GREATEST(a."FromNodeId", b."FromNodeId"), 1, @posterior,
                                       jsonb_build_object('identifierKey', n."Key", 'identifierValue', n."Value", 'edge', d."Name",
                                           'records', k."K"),
                                       1, (now() at time zone 'utc')
                                   FROM "GraphEdge" a
                                   JOIN "GraphEdge" b ON b."TenantRegistryId" = a."TenantRegistryId"
                                       AND b."GraphRegistryEdgeGuid" = a."GraphRegistryEdgeGuid" AND b."ToNodeId" = a."ToNodeId"
                                       AND b."FromNodeId" > a."FromNodeId"
                                   JOIN "GraphRegistryEdge" d ON d."Guid" = a."GraphRegistryEdgeGuid" AND COALESCE(d."Deleted", 0) = 0
                                       AND d."Hard" = 1
                                   JOIN "GraphNode" n ON n."Id" = a."ToNodeId" AND n."Hub" = 0
                                   JOIN "GraphNode" fa ON fa."Id" = a."FromNodeId"
                                   JOIN "GraphNode" fb ON fb."Id" = b."FromNodeId" AND fb."Key" = fa."Key"
                                   JOIN (SELECT "GraphRegistryEdgeGuid" AS "Def", "ToNodeId" AS "To", COUNT(DISTINCT "FromNodeId") AS "K"
                                         FROM "GraphEdge" WHERE "TenantRegistryId" = @tenant AND "Restricted" = 0
                                         GROUP BY "GraphRegistryEdgeGuid", "ToNodeId" HAVING COUNT(DISTINCT "FromNodeId") <= @maximum) k
                                       ON k."Def" = a."GraphRegistryEdgeGuid" AND k."To" = a."ToNodeId"
                                   WHERE a."TenantRegistryId" = @tenant AND a."Restricted" = 0 AND b."Restricted" = 0
                                   ON CONFLICT ("TenantRegistryId","NodeIdA","NodeIdB") DO NOTHING
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, double posterior, int maximumCluster,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId),
                new DataParameter("posterior", posterior),
                new DataParameter("maximum", maximumCluster));
        }
    }
}