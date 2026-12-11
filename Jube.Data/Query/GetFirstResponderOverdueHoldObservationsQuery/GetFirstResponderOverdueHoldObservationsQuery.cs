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

namespace Jube.Data.Query.GetFirstResponderOverdueHoldObservationsQuery
{
    public class GetFirstResponderOverdueHoldObservationsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT m."Guid" AS "EntityAnalysisModelGuid",
                                          COUNT(*)::bigint AS "Overdue"
                                   FROM "Archive" a
                                   INNER JOIN "EntityAnalysisModel" m ON m."Id" = a."EntityAnalysisModelId"
                                   WHERE a."Json" @> '{"hold":{"stateId":1}}'::jsonb
                                     AND (a."Json"->'hold'->>'dueDate')::timestamp < @To
                                     AND coalesce(m."Deleted", 0) = 0
                                   GROUP BY m."Guid"
                                   ORDER BY m."Guid"
                                   """;

        public Task<List<GetFirstResponderOverdueHoldObservationsQueryDto>> ExecuteAsync(DateTime to,
            CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Sql, new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderOverdueHoldObservationsQueryDto>(token);
        }
    }
}
