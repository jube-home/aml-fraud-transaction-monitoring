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

namespace Jube.Data.Query.UpdateGraphNodeDistancesQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpdateGraphNodeDistancesQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "GraphNode" n SET
                                       "DistanceToConfirmed" = u."Confirmed", "ConfirmedWithin1" = u."Within1", "ConfirmedWithin2" = u."Within2",
                                       "ConfirmedWithin3" = u."Within3", "DistanceToNotConfirmed" = u."NotConfirmed", "PropagationScore" = u."Propagation",
                                       "ComputedDate" = @now
                                   FROM unnest(@ids::bigint[], @confirmed::smallint[], @within1::integer[], @within2::integer[], @within3::integer[],
                                               @notConfirmed::smallint[], @propagation::double precision[])
                                        AS u("Id", "Confirmed", "Within1", "Within2", "Within3", "NotConfirmed", "Propagation")
                                   WHERE n."Id" = u."Id" AND n."TenantRegistryId" = @tenant
                                   """;

        public Task<int> ExecuteAsync(int tenantRegistryId, DateTime computedDate, long[] ids, short?[] confirmed,
            int[] within1, int[] within2, int[] within3, short?[] notConfirmed, double[] propagation,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("now", computedDate, DataType.DateTime2),
                new DataParameter("ids", ids),
                new DataParameter("confirmed", confirmed),
                new DataParameter("within1", within1),
                new DataParameter("within2", within2),
                new DataParameter("within3", within3),
                new DataParameter("notConfirmed", notConfirmed),
                new DataParameter("propagation", propagation));
        }
    }
}