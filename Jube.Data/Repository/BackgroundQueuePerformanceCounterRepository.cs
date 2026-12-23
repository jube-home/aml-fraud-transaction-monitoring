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
    public class BackgroundQueuePerformanceCounterRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<BackgroundQueuePerformanceCounter> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<IEnumerable<BackgroundQueuePerformanceCounter>> GetLastAsync(int take, DateTime? from,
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

            var depth = entries.Select(s => (double)s.Depth.GetValueOrDefault()).ToArray();

            var maximumDepth = entries.Select(s => (double)s.MaximumDepth.GetValueOrDefault()).ToArray();

            var enqueued = entries.Select(s => (double)s.Enqueued.GetValueOrDefault()).ToArray();

            var dequeued = entries.Select(s => (double)s.Dequeued.GetValueOrDefault()).ToArray();

            var dropped = entries.Select(s => (double)s.Dropped.GetValueOrDefault()).ToArray();

            var oldestMilliseconds = entries.Where(s => s.OldestMilliseconds.HasValue)
                .Select(s => (double)s.OldestMilliseconds!.Value).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["depth"] = depth,
                ["maximumDepth"] = maximumDepth,
                ["enqueued"] = enqueued,
                ["dequeued"] = dequeued,
                ["dropped"] = dropped,
                ["oldestMilliseconds"] = oldestMilliseconds
            });
        }

        private IQueryable<BackgroundQueuePerformanceCounter> BuildFilteredQuery(DateTime? from, DateTime? to,
            string search,
            double? samplePercentage)
        {
            var query = dbContext.BackgroundQueuePerformanceCounter.AsQueryable();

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

                query = query.Where(w => w.Queue.ToLower().Contains(term) || w.Instance.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<BackgroundQueuePerformanceCounter> ApplySort(
            IQueryable<BackgroundQueuePerformanceCounter> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "queue" => query.OrderByField(o => o.Queue, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "depth" => query.OrderByField(o => o.Depth, descending),
                "maximumDepth" => query.OrderByField(o => o.MaximumDepth, descending),
                "enqueued" => query.OrderByField(o => o.Enqueued, descending),
                "dequeued" => query.OrderByField(o => o.Dequeued, descending),
                "dropped" => query.OrderByField(o => o.Dropped, descending),
                "oldestMilliseconds" => query.OrderByField(o => o.OldestMilliseconds, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}