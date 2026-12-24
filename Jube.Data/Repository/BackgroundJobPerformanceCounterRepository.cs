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
    public class BackgroundJobPerformanceCounterRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<BackgroundJobPerformanceCounter> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<IEnumerable<BackgroundJobPerformanceCounter>> GetLastAsync(int take, DateTime? from,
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

            var runs = entries.Select(s => (double)s.Runs.GetValueOrDefault()).ToArray();

            var failures = entries.Select(s => (double)s.Failures.GetValueOrDefault()).ToArray();

            var skipped = entries.Select(s => (double)s.Skipped.GetValueOrDefault()).ToArray();

            var items = entries.Select(s => (double)s.Items.GetValueOrDefault()).ToArray();

            var totalMilliseconds = entries.Select(s => (double)s.TotalMilliseconds.GetValueOrDefault()).ToArray();

            var maximumMilliseconds = entries.Select(s => (double)s.MaximumMilliseconds.GetValueOrDefault()).ToArray();

            var runningMilliseconds = entries.Select(s => (double)s.RunningMilliseconds.GetValueOrDefault()).ToArray();

            var consecutiveFailures = entries.Select(s => (double)s.ConsecutiveFailures.GetValueOrDefault()).ToArray();

            var workers = entries.Select(s => (double)s.Workers.GetValueOrDefault()).ToArray();

            var alive = entries.Select(s => (double)s.Alive.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["runs"] = runs,
                ["failures"] = failures,
                ["skipped"] = skipped,
                ["items"] = items,
                ["totalMilliseconds"] = totalMilliseconds,
                ["maximumMilliseconds"] = maximumMilliseconds,
                ["runningMilliseconds"] = runningMilliseconds,
                ["consecutiveFailures"] = consecutiveFailures,
                ["workers"] = workers,
                ["alive"] = alive
            });
        }

        private IQueryable<BackgroundJobPerformanceCounter> BuildFilteredQuery(DateTime? from, DateTime? to,
            string search,
            double? samplePercentage)
        {
            var query = dbContext.BackgroundJobPerformanceCounter.AsQueryable();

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

                query = query.Where(w => w.Job.ToLower().Contains(term) || w.Instance.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<BackgroundJobPerformanceCounter> ApplySort(
            IQueryable<BackgroundJobPerformanceCounter> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "job" => query.OrderByField(o => o.Job, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "alive" => query.OrderByField(o => o.Alive, descending),
                "workers" => query.OrderByField(o => o.Workers, descending),
                "runs" => query.OrderByField(o => o.Runs, descending),
                "failures" => query.OrderByField(o => o.Failures, descending),
                "skipped" => query.OrderByField(o => o.Skipped, descending),
                "items" => query.OrderByField(o => o.Items, descending),
                "totalMilliseconds" => query.OrderByField(o => o.TotalMilliseconds, descending),
                "maximumMilliseconds" => query.OrderByField(o => o.MaximumMilliseconds, descending),
                "runningMilliseconds" => query.OrderByField(o => o.RunningMilliseconds, descending),
                "consecutiveFailures" => query.OrderByField(o => o.ConsecutiveFailures, descending),
                "lastStartedDate" => query.OrderByField(o => o.LastStartedDate, descending),
                "lastCompletedDate" => query.OrderByField(o => o.LastCompletedDate, descending),
                "lastFailedDate" => query.OrderByField(o => o.LastFailedDate, descending),
                "lastError" => query.OrderByField(o => o.LastError, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}