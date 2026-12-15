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

namespace Jube.Data.Query.GetFirstResponderRuntimeObservationsQuery
{
    public class GetFirstResponderRuntimeObservationsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   WITH s AS (
                                       SELECT "Instance", "CreatedDate", "ThreadPoolQueueLength", "ThreadPoolWorkerThreadsBusy", "ProcessorCount",
                                              "ContainerCpuLimitCores", "ContainerMemoryUsageBytes", "ContainerMemoryLimitBytes",
                                              GREATEST("ContainerCpuThrottledPeriods" - LAG("ContainerCpuThrottledPeriods") OVER w, 0) AS "Throttled",
                                              GREATEST("GcPauseTimeMicroseconds" - LAG("GcPauseTimeMicroseconds") OVER w, 0) AS "GcPause",
                                              GREATEST("CpuTimeMicroseconds" - LAG("CpuTimeMicroseconds") OVER w, 0) AS "Cpu",
                                              GREATEST("LockContentionCount" - LAG("LockContentionCount") OVER w, 0) AS "Locks"
                                       FROM "DotNetRuntimeMetric"
                                       WHERE "CreatedDate" >= @From AND "CreatedDate" < @To
                                       WINDOW w AS (PARTITION BY "Instance" ORDER BY "CreatedDate", "Id"))
                                   SELECT "Instance",
                                          COUNT(*)::bigint AS "Samples",
                                          MAX("ThreadPoolQueueLength")::float8 AS "QueueLengthMaximum",
                                          AVG("ThreadPoolQueueLength")::float8 AS "QueueLengthMean",
                                          MAX("ThreadPoolWorkerThreadsBusy")::float8 AS "WorkersBusyMaximum",
                                          MAX("ProcessorCount")::float8 AS "ProcessorCount",
                                          MAX("ContainerCpuLimitCores")::float8 AS "ContainerCpuLimitCores",
                                          MAX(CASE WHEN "ContainerMemoryLimitBytes" > 0
                                                   THEN "ContainerMemoryUsageBytes"::float8 / "ContainerMemoryLimitBytes" END)::float8 AS "MemoryShareMaximum",
                                          SUM("Throttled")::float8 AS "ThrottledPeriods",
                                          SUM("GcPause")::float8 AS "GcPauseMicroseconds",
                                          SUM("Cpu")::float8 AS "CpuMicroseconds",
                                          SUM("Locks")::float8 AS "LockContentions",
                                          EXTRACT(EPOCH FROM MAX("CreatedDate") - MIN("CreatedDate"))::float8 AS "SpanSeconds"
                                   FROM s
                                   GROUP BY "Instance"
                                   ORDER BY "Instance"
                                   """;

        public Task<List<GetFirstResponderRuntimeObservationsQueryDto>> ExecuteAsync(DateTime from, DateTime to,
            CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Sql,
                    new DataParameter("From", from, DataType.DateTime2),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderRuntimeObservationsQueryDto>(token);
        }
    }
}