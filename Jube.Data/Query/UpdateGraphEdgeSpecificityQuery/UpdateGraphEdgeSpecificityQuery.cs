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

namespace Jube.Data.Query.UpdateGraphEdgeSpecificityQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphEdgeSpecificityQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH counts AS (
                                       SELECT e."GraphRegistryEdgeGuid" AS "Def", e."ToNodeId", COUNT(DISTINCT e."FromNodeId") AS "K"
                                       FROM "GraphEdge" e WHERE e."TenantRegistryId" = @tenant AND e."KindId" <> 2
                                       GROUP BY e."GraphRegistryEdgeGuid", e."ToNodeId")
                                   UPDATE "GraphEdge" e SET "Specificity" = 1.0 / LN(2 + c."K")
                                   FROM counts c
                                   WHERE e."TenantRegistryId" = @tenant AND e."GraphRegistryEdgeGuid" = c."Def" AND e."ToNodeId" = c."ToNodeId"
                                     AND ABS(e."Specificity" - 1.0 / LN(2 + c."K")) > 1e-6
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32));
        }
    }
}