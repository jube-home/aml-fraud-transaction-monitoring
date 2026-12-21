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
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Models;
using LinqToDB.Async;

namespace Jube.Data.Helpers
{
    public static class BoundedReads
    {
        public static async Task<List<T>> ToBoundedListAsync<T>(this IQueryable<T> query, DbContext dbContext,
            int timeoutSeconds = SummaryStatistics.StatementTimeoutSeconds,
            CancellationToken token = default)
        {
            var previous = dbContext.CommandTimeout;
            dbContext.CommandTimeout = timeoutSeconds;

            try
            {
                return await query.ToListAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!token.IsCancellationRequested && IsTimeout(ex))
            {
                return [];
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

        public static async Task<double[]> ToBoundedArrayAsync(this IQueryable<double> query, DbContext dbContext,
            int timeoutSeconds = SummaryStatistics.StatementTimeoutSeconds,
            CancellationToken token = default)
        {
            return
            [
                .. await query.ToBoundedListAsync(dbContext, timeoutSeconds: timeoutSeconds, token: token)
                    .ConfigureAwait(false)
            ];
        }

        private static bool IsTimeout(Exception exception)
        {
            return BackgroundJobErrors.Classify(exception) is BackgroundJobErrorCategory.DatabaseTimeout
                or BackgroundJobErrorCategory.Timeout;
        }
    }
}