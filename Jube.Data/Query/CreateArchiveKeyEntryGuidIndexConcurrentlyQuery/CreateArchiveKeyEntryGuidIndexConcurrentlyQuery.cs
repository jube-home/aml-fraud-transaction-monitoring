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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using LinqToDB.Data;

namespace Jube.Data.Query.CreateArchiveKeyEntryGuidIndexConcurrentlyQuery
{
    public class CreateArchiveKeyEntryGuidIndexConcurrentlyQuery(DbContext dbContext)
    {
        public async Task ExecuteAsync(string indexName, string tableName, int commandTimeoutSeconds,
            CancellationToken token = default)
        {
            SqlIdentifier.Verify(indexName, nameof(indexName));
            SqlIdentifier.Verify(tableName, nameof(tableName));

            var sql = "create index concurrently if not exists \"" + indexName + "\" on \"" + tableName + "\" " +
                      "(\"EntityAnalysisModelInstanceEntryGuid\") include (\"Key\", \"KeyValueString\", " +
                      "\"KeyValueInteger\", \"KeyValueFloat\", \"KeyValueLong\", \"Version\")";

            var previous = dbContext.CommandTimeout;
            dbContext.CommandTimeout = Math.Max(0, commandTimeoutSeconds);

            try
            {
                await dbContext.ExecuteAsync(sql, token).ConfigureAwait(false);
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
