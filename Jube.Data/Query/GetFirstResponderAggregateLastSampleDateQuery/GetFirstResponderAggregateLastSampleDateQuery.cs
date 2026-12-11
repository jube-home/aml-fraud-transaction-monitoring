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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetFirstResponderAggregateLastSampleDateQuery
{
    public class GetFirstResponderAggregateLastSampleDateQuery(DbContext dbContext)
    {
        public static string BuildSql(FirstResponderAggregate aggregate)
        {
            var filter = string.IsNullOrEmpty(aggregate.Filter) ? string.Empty : $" AND ({aggregate.Filter})";

            return $"SELECT MAX(\"{aggregate.TimeColumn}\") AS \"LastSampleDate\" FROM \"{aggregate.Table}\" " +
                   $"WHERE \"{aggregate.TimeColumn}\" < @To{filter}";
        }

        public async Task<GetFirstResponderAggregateLastSampleDateQueryDto> ExecuteAsync(
            FirstResponderAggregate aggregate, DateTime to, CancellationToken token = default)
        {
            var rows = await new CommandInfo(dbContext, BuildSql(aggregate),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderAggregateLastSampleDateQueryDto>(token).ConfigureAwait(false);

            return rows.FirstOrDefault() ?? new GetFirstResponderAggregateLastSampleDateQueryDto();
        }
    }
}
