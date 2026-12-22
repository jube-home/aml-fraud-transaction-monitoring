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

namespace Jube.Data.Query.UpdateGraphEdgeHubsQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphEdgeHubsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphEdge" e SET "FromHub" = f."Hub", "ToHub" = t."Hub"
                                   FROM "GraphNode" f, "GraphNode" t
                                   WHERE e."TenantRegistryId" = @tenant AND f."Id" = e."FromNodeId" AND t."Id" = e."ToNodeId"
                                     AND (e."FromHub" <> f."Hub" OR e."ToHub" <> t."Hub")
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32));
        }
    }
}