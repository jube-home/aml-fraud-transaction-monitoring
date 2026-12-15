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

namespace Jube.Data.Query.UpdateGraphNodeHubsQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphNodeHubsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphNode" n SET "Hub" = 1,
                                       "HubByEdgeGuids" = (SELECT ARRAY_AGG(DISTINCT h."Def") FROM unnest(@nodes::bigint[], @defs::uuid[]) AS h("Node", "Def") WHERE h."Node" = n."Id")
                                   WHERE n."TenantRegistryId" = @tenant AND n."HubOverrideId" <> 1 AND n."Id" = ANY(@nodes::bigint[])
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, long[] nodeIds, Guid[] graphRegistryEdgeGuids,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("nodes", nodeIds),
                new DataParameter("defs", graphRegistryEdgeGuids));
        }
    }
}