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

namespace Jube.Data.Query.GetFirstResponderBackgroundJobObservationsQuery
{
    public class GetFirstResponderBackgroundJobObservationsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH s AS (
                                       SELECT "Instance", "Job", "ConsecutiveFailures", "RunningMilliseconds",
                                              ROW_NUMBER() OVER (PARTITION BY "Instance", "Job" ORDER BY "CreatedDate" DESC, "Id" DESC) AS "Latest",
                                              GREATEST("Runs" - LAG("Runs") OVER w, 0) AS "RunsDelta",
                                              GREATEST("Failures" - LAG("Failures") OVER w, 0) AS "FailuresDelta"
                                       FROM "BackgroundJobPerformanceCounter"
                                       WHERE "CreatedDate" >= @From AND "CreatedDate" < @To
                                       WINDOW w AS (PARTITION BY "Instance", "Job" ORDER BY "CreatedDate", "Id"))
                                   SELECT "Instance", "Job",
                                          COUNT(*)::bigint AS "Samples",
                                          MAX("ConsecutiveFailures") FILTER (WHERE "Latest" = 1)::float8 AS "ConsecutiveFailures",
                                          MAX("RunningMilliseconds") FILTER (WHERE "Latest" = 1)::float8 AS "RunningMilliseconds",
                                          SUM("RunsDelta")::float8 AS "Runs",
                                          SUM("FailuresDelta")::float8 AS "Failures"
                                   FROM s
                                   GROUP BY "Instance", "Job"
                                   ORDER BY "Instance", "Job"
                                   """;

        public Task<List<GetFirstResponderBackgroundJobObservationsQueryDto>> ExecuteAsync(DateTime from, DateTime to,
            CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Sql,
                    new DataParameter("From", from, DataType.DateTime2),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderBackgroundJobObservationsQueryDto>(token);
        }
    }
}