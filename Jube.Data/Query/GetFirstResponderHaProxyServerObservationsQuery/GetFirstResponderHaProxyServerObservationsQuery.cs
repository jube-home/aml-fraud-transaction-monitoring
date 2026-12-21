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

namespace Jube.Data.Query.GetFirstResponderHaProxyServerObservationsQuery
{
    public class GetFirstResponderHaProxyServerObservationsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH s AS (
                                       SELECT "PxName", "SvName", "Status", "Qcur",
                                              ROW_NUMBER() OVER (PARTITION BY "PxName", "SvName" ORDER BY "CreatedDate" DESC, "Id" DESC) AS "Latest",
                                              GREATEST("ChkFail" - LAG("ChkFail") OVER w, 0) AS "ChkFailDelta",
                                              GREATEST("Hrsp2Xx" - LAG("Hrsp2Xx") OVER w, 0) AS "Hrsp2XxDelta",
                                              GREATEST("Hrsp5Xx" - LAG("Hrsp5Xx") OVER w, 0) AS "Hrsp5XxDelta"
                                       FROM "HAProxyServerStatus"
                                       WHERE "CreatedDate" >= @From AND "CreatedDate" < @To
                                       WINDOW w AS (PARTITION BY "Instance", "PxName", "SvName" ORDER BY "CreatedDate", "Id"))
                                   SELECT "PxName", "SvName",
                                          COUNT(*)::bigint AS "Samples",
                                          MAX("Status") FILTER (WHERE "Latest" = 1) AS "StatusLatest",
                                          SUM("ChkFailDelta")::float8 AS "CheckFailures",
                                          SUM("Hrsp2XxDelta")::float8 AS "Responses2Xx",
                                          SUM("Hrsp5XxDelta")::float8 AS "Responses5Xx",
                                          MAX("Qcur")::float8 AS "QueueCurrentMaximum"
                                   FROM s
                                   GROUP BY "PxName", "SvName"
                                   ORDER BY "PxName", "SvName"
                                   """;

        public Task<List<GetFirstResponderHaProxyServerObservationsQueryDto>> ExecuteAsync(DateTime from, DateTime to,
            CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Sql,
                    new DataParameter("From", from, DataType.DateTime2),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderHaProxyServerObservationsQueryDto>(token);
        }
    }
}