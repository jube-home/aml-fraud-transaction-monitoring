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
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Jube.Data.Helpers.Models;

namespace Jube.Data.Helpers
{
    public static class ChunkedPurge
    {
        public static async Task<long> DeleteOlderThanAsync<T, TKey>(DbContext dbContext,
            Expression<Func<T, bool>> olderThanPredicate, Expression<Func<T, TKey>> idSelector,
            Func<List<TKey>, Expression<Func<T, bool>>> byIdsPredicate, int chunkSize,
            CancellationToken token = default) where T : class
        {
            var totalDeleted = 0L;

            while (!token.IsCancellationRequested)
            {
                var ids = await dbContext.GetTable<T>()
                    .Where(olderThanPredicate)
                    .OrderBy(idSelector)
                    .Select(idSelector)
                    .Take(chunkSize)
                    .ToListAsync(token).ConfigureAwait(false);

                if (ids.Count == 0)
                {
                    break;
                }

                var deletedThisChunk = await dbContext.GetTable<T>()
                    .Where(byIdsPredicate(ids))
                    .DeleteAsync(token).ConfigureAwait(false);

                totalDeleted += deletedThisChunk;

                if (ids.Count < chunkSize)
                {
                    break;
                }
            }

            return totalDeleted;
        }

        public static async Task<long> DeleteFamilyOlderThanAsync(DbContext dbContext, string parentTable,
            string whereSql, IReadOnlyList<PurgeChild> children, DateTime cutoff, int chunkSize,
            bool orderById = true,
            CancellationToken token = default)
        {
            var totalDeleted = 0L;
            var sql = FamilyChunkSql(parentTable, whereSql, children, chunkSize, orderById);

            while (!token.IsCancellationRequested)
            {
                var deleted = await dbContext.QueryToListAsync<int>(sql, token, new DataParameter("cutoff", cutoff))
                    .ConfigureAwait(false);

                totalDeleted += deleted.Count;

                if (deleted.Count == 0)
                {
                    break;
                }
            }

            return totalDeleted;
        }

        public static string FamilyChunkSql(string parentTable, string whereSql, IReadOnlyList<PurgeChild> children,
            int chunkSize, bool orderById = true)
        {
            var builder = new StringBuilder();
            var order = orderById ? " ORDER BY p.\"Id\"" : string.Empty;

            builder.Append(
                $"WITH doomed AS (SELECT p.\"Id\" AS id FROM \"{parentTable}\" p WHERE {whereSql}{order} LIMIT {chunkSize})");

            for (var i = 0; i < children.Count; i++)
            {
                builder.Append(
                    $", c{i} AS (DELETE FROM \"{children[i].Table}\" WHERE \"{children[i].ForeignKeyColumn}\" IN (SELECT id FROM doomed))");
            }

            builder.Append($" DELETE FROM \"{parentTable}\" WHERE \"Id\" IN (SELECT id FROM doomed) RETURNING 1");

            return builder.ToString();
        }
    }
}
