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

namespace Jube.Data.Query.ClearGraphNodeDistancesQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class ClearGraphNodeDistancesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphNode" SET "DistanceToConfirmed" = NULL, "ConfirmedWithin1" = NULL, "ConfirmedWithin2" = NULL,
                                       "ConfirmedWithin3" = NULL, "DistanceToNotConfirmed" = NULL, "PropagationScore" = NULL
                                   WHERE "TenantRegistryId" = @tenant AND ("DistanceToConfirmed" IS NOT NULL OR "DistanceToNotConfirmed" IS NOT NULL
                                       OR "PropagationScore" IS NOT NULL)
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32));
        }
    }
}