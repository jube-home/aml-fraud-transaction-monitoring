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
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Dto.Payload;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class DynamicSqlPerformanceCounterRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<DynamicSqlPerformanceCounter> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<IEnumerable<DynamicSqlPerformanceCounter>> GetLastAsync(int take, DateTime? from,
            DateTime? to,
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

            var executions = entries.Select(s => (double)s.Executions.GetValueOrDefault()).ToArray();

            var failures = entries.Select(s => (double)s.Failures.GetValueOrDefault()).ToArray();

            var timeouts = entries.Select(s => (double)s.Timeouts.GetValueOrDefault()).ToArray();

            var cancellations = entries.Select(s => (double)s.Cancellations.GetValueOrDefault()).ToArray();

            var rowLimitHits = entries.Select(s => (double)s.RowLimitHits.GetValueOrDefault()).ToArray();

            var rows = entries.Select(s => (double)s.Rows.GetValueOrDefault()).ToArray();

            var totalMilliseconds = entries.Select(s => (double)s.TotalMilliseconds.GetValueOrDefault()).ToArray();

            var maximumMilliseconds = entries.Select(s => (double)s.MaximumMilliseconds.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["executions"] = executions,
                ["failures"] = failures,
                ["timeouts"] = timeouts,
                ["cancellations"] = cancellations,
                ["rowLimitHits"] = rowLimitHits,
                ["rows"] = rows,
                ["totalMilliseconds"] = totalMilliseconds,
                ["maximumMilliseconds"] = maximumMilliseconds
            });
        }

        private IQueryable<DynamicSqlPerformanceCounter> BuildFilteredQuery(DateTime? from, DateTime? to, string search,
            double? samplePercentage)
        {
            var query = dbContext.DynamicSqlPerformanceCounter.AsQueryable();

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

                query = query.Where(w => w.Consumer.ToLower().Contains(term) || w.Instance.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<DynamicSqlPerformanceCounter> ApplySort(
            IQueryable<DynamicSqlPerformanceCounter> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "consumer" => query.OrderByField(o => o.Consumer, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "executions" => query.OrderByField(o => o.Executions, descending),
                "failures" => query.OrderByField(o => o.Failures, descending),
                "timeouts" => query.OrderByField(o => o.Timeouts, descending),
                "cancellations" => query.OrderByField(o => o.Cancellations, descending),
                "rowLimitHits" => query.OrderByField(o => o.RowLimitHits, descending),
                "rows" => query.OrderByField(o => o.Rows, descending),
                "totalMilliseconds" => query.OrderByField(o => o.TotalMilliseconds, descending),
                "maximumMilliseconds" => query.OrderByField(o => o.MaximumMilliseconds, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}