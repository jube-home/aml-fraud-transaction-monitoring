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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetFirstResponderBackgroundQueueObservationsQuery
{
    public class GetFirstResponderBackgroundQueueObservationsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH s AS (
                                       SELECT "Instance", "Queue", "Depth", "Dropped", "OldestMilliseconds",
                                              ROW_NUMBER() OVER (PARTITION BY "Instance", "Queue" ORDER BY "CreatedDate" DESC, "Id" DESC) AS "Latest"
                                       FROM "BackgroundQueuePerformanceCounter"
                                       WHERE "CreatedDate" >= @From AND "CreatedDate" < @To)
                                   SELECT "Instance", "Queue",
                                          COUNT(*)::bigint AS "Samples",
                                          MAX("Depth") FILTER (WHERE "Latest" = 1)::float8 AS "DepthLatest",
                                          MAX("Depth")::float8 AS "DepthMaximum",
                                          SUM("Dropped")::float8 AS "Dropped",
                                          MAX("OldestMilliseconds")::float8 AS "OldestMillisecondsMaximum"
                                   FROM s
                                   GROUP BY "Instance", "Queue"
                                   ORDER BY "Instance", "Queue"
                                   """;

        public Task<List<GetFirstResponderBackgroundQueueObservationsQueryDto>> ExecuteAsync(DateTime from, DateTime to,
            CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Sql,
                    new DataParameter("From", from, DataType.DateTime2),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderBackgroundQueueObservationsQueryDto>(token);
        }
    }
}