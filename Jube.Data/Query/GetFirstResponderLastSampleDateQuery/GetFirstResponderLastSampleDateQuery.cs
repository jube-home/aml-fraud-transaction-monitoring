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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetFirstResponderLastSampleDateQuery
{
    public class GetFirstResponderLastSampleDateQuery(DbContext dbContext)
    {
        private static readonly IReadOnlyDictionary<FirstResponderSampledTable, string> statements =
            new Dictionary<FirstResponderSampledTable, string>
            {
                [FirstResponderSampledTable.DotNetRuntimeMetric] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "DotNetRuntimeMetric" WHERE "CreatedDate" < @To""",
                [FirstResponderSampledTable.BackgroundJobPerformanceCounter] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "BackgroundJobPerformanceCounter" WHERE "CreatedDate" < @To""",
                [FirstResponderSampledTable.BackgroundQueuePerformanceCounter] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "BackgroundQueuePerformanceCounter" WHERE "CreatedDate" < @To""",
                [FirstResponderSampledTable.HaProxyServerStatus] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "HAProxyServerStatus" WHERE "CreatedDate" < @To""",
                [FirstResponderSampledTable.HaProxyReachabilityProbe] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "HAProxyReachabilityProbe" WHERE "CreatedDate" < @To""",
                [FirstResponderSampledTable.OverlayNetworkTaskDrift] =
                    """SELECT MAX("CreatedDate") AS "LastSampleDate" FROM "OverlayNetworkTaskDrift" WHERE "CreatedDate" < @To"""
            };

        public async Task<GetFirstResponderLastSampleDateQueryDto> ExecuteAsync(FirstResponderSampledTable table,
            DateTime to, CancellationToken token = default)
        {
            var rows = await new CommandInfo(dbContext, statements[table],
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderLastSampleDateQueryDto>(token).ConfigureAwait(false);

            return rows.FirstOrDefault() ?? new GetFirstResponderLastSampleDateQueryDto();
        }
    }
}
