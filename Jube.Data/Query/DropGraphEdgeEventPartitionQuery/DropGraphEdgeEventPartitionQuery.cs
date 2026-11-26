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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using LinqToDB.Data;

namespace Jube.Data.Query.DropGraphEdgeEventPartitionQuery
{
    public class DropGraphEdgeEventPartitionQuery(DbContext dbContext)
    {
        public async Task ExecuteAsync(string name, CancellationToken token = default)
        {
            SqlIdentifier.Verify(name, nameof(name));

            var previous = dbContext.CommandTimeout;
            dbContext.CommandTimeout = 0;

            try
            {
                await dbContext.ExecuteAsync($"drop table if exists public.\"{name}\"", token).ConfigureAwait(false);
            }
            finally
            {
                if (previous < 0)
                {
                    await dbContext.ResetCommandTimeoutAsync().ConfigureAwait(false);
                }
                else
                {
                    dbContext.CommandTimeout = previous;
                }
            }
        }
    }
}
