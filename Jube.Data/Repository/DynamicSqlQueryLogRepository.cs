/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Helpers;
using Jube.Dto.Payload;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;
using Jube.Data.Repository.Models;

namespace Jube.Data.Repository
{
    public class DynamicSqlQueryLogRepository(DbContext dbContext)
    {
        public Task InsertAsync(string sql, int? conversationId, string createdUser, bool succeeded,
            int? rowCount, long durationMs, string errorMessage, CancellationToken token = default)
        {
            return dbContext.InsertAsync(new DynamicSqlQueryLog
            {
                AskJoobyConversationId = conversationId,
                CreatedUser = createdUser,
                Sql = sql,
                Succeeded = succeeded,
                RowCount = rowCount,
                DurationMs = durationMs,
                ErrorMessage = errorMessage,
                CreatedDate = DateTime.UtcNow
            }, token: token);
        }

        public Task<List<DynamicSqlQueryLog>> ListByConversationAsync(int conversationId,
            CancellationToken token = default)
        {
            return dbContext.DynamicSqlQueryLog
                .Where(w => w.AskJoobyConversationId == conversationId)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<IEnumerable<DynamicSqlQueryLogRow>> GetLastAsync(int take, DateTime? from, DateTime? to,
            string search, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, string search,
            double? samplePercentage, CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, search, samplePercentage).CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, string search,
            double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, search, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap));

            var entries = await query.ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            var rowCount = entries.Select(s => (double)s.RowCount.GetValueOrDefault()).ToArray();

            var durationMs = entries.Select(s => (double)s.DurationMs).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["rowCount"] = rowCount,
                ["durationMs"] = durationMs
            });
        }

        private IQueryable<DynamicSqlQueryLogRow> BuildFilteredQuery(DateTime? from, DateTime? to, string search,
            double? samplePercentage)
        {
            var query =
                from l in dbContext.DynamicSqlQueryLog
                select new DynamicSqlQueryLogRow
                {
                    Id = l.Id,
                    CreatedDate = l.CreatedDate,
                    CreatedUser = l.CreatedUser,
                    Outcome = l.Succeeded
                        ? 0
                        : l.ErrorMessage != null && (l.ErrorMessage.ToLower().Contains("timeout") ||
                                                     l.ErrorMessage.ToLower().Contains("timed out"))
                            ? 2
                            : 1,
                    RowCount = l.RowCount,
                    DurationMs = l.DurationMs
                };

            if (from is { } fromValue)
            {
                query = query.Where(w => w.CreatedDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.CreatedDate <= toValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLowerInvariant();

                query = query.Where(w => w.CreatedUser.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<DynamicSqlQueryLogRow> ApplySort(IQueryable<DynamicSqlQueryLogRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "createdUser" => query.OrderByField(o => o.CreatedUser, descending),
                "outcome" => query.OrderByField(o => o.Outcome, descending),
                "rowCount" => query.OrderByField(o => o.RowCount, descending),
                "durationMs" => query.OrderByField(o => o.DurationMs, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}