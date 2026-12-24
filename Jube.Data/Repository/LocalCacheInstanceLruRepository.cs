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

using System.Collections.Generic;
using System.Linq;
using Jube.Data.Helpers;
using Jube.Dto.Payload;
using LinqToDB.Async;
using Jube.Data.Repository.Models;

namespace Jube.Data.Repository
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using Poco;

    public class LocalCacheInstanceLruRepository(DbContext dbContext)
    {
        public async Task<LocalCacheInstanceLru> InsertAsync(LocalCacheInstanceLru model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<IEnumerable<LocalCacheInstanceLruRow>> GetLastAsync(int take, DateTime? from, DateTime? to,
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

            var bytes = entries.Select(s => (double)s.Bytes.GetValueOrDefault()).ToArray();

            var count = entries.Select(s => (double)s.Count.GetValueOrDefault()).ToArray();

            var requestBytes = entries.Select(s => (double)s.RequestBytes.GetValueOrDefault()).ToArray();

            var requestCount = entries.Select(s => (double)s.RequestCount.GetValueOrDefault()).ToArray();

            var addBytes = entries.Select(s => (double)s.AddBytes.GetValueOrDefault()).ToArray();

            var addCount = entries.Select(s => (double)s.AddCount.GetValueOrDefault()).ToArray();

            var removeBytes = entries.Select(s => (double)s.RemoveBytes.GetValueOrDefault()).ToArray();

            var removeCount = entries.Select(s => (double)s.RemoveCount.GetValueOrDefault()).ToArray();

            var evictionBytes = entries.Select(s => (double)s.EvictionBytes.GetValueOrDefault()).ToArray();

            var evictionCount = entries.Select(s => (double)s.EvictionCount.GetValueOrDefault()).ToArray();

            var updateBytes = entries.Select(s => (double)s.UpdateBytes.GetValueOrDefault()).ToArray();

            var updateCount = entries.Select(s => (double)s.UpdateCount.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["bytes"] = bytes,
                ["count"] = count,
                ["requestBytes"] = requestBytes,
                ["requestCount"] = requestCount,
                ["addBytes"] = addBytes,
                ["addCount"] = addCount,
                ["removeBytes"] = removeBytes,
                ["removeCount"] = removeCount,
                ["evictionBytes"] = evictionBytes,
                ["evictionCount"] = evictionCount,
                ["updateBytes"] = updateBytes,
                ["updateCount"] = updateCount
            });
        }

        private IQueryable<LocalCacheInstanceLruRow> BuildFilteredQuery(DateTime? from, DateTime? to, string search,
            double? samplePercentage)
        {
            var query =
                from l in dbContext.LocalCacheInstanceLru
                join i in dbContext.LocalCacheInstance on l.LocalCacheInstanceId equals i.Id into instances
                from i in instances.DefaultIfEmpty()
                select new LocalCacheInstanceLruRow
                {
                    Id = l.Id,
                    CreatedDate = l.CreatedDate,
                    Instance = i.Instance,
                    Bytes = l.Bytes,
                    Count = l.Count,
                    RequestBytes = l.RequestBytes,
                    RequestCount = l.RequestCount,
                    AddBytes = l.AddBytes,
                    AddCount = l.AddCount,
                    RemoveBytes = l.RemoveBytes,
                    RemoveCount = l.RemoveCount,
                    EvictionBytes = l.EvictionBytes,
                    EvictionCount = l.EvictionCount,
                    UpdateBytes = l.UpdateBytes,
                    UpdateCount = l.UpdateCount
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

                query = query.Where(w => w.Instance.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<LocalCacheInstanceLruRow> ApplySort(IQueryable<LocalCacheInstanceLruRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "bytes" => query.OrderByField(o => o.Bytes, descending),
                "count" => query.OrderByField(o => o.Count, descending),
                "requestBytes" => query.OrderByField(o => o.RequestBytes, descending),
                "requestCount" => query.OrderByField(o => o.RequestCount, descending),
                "addBytes" => query.OrderByField(o => o.AddBytes, descending),
                "addCount" => query.OrderByField(o => o.AddCount, descending),
                "removeBytes" => query.OrderByField(o => o.RemoveBytes, descending),
                "removeCount" => query.OrderByField(o => o.RemoveCount, descending),
                "evictionBytes" => query.OrderByField(o => o.EvictionBytes, descending),
                "evictionCount" => query.OrderByField(o => o.EvictionCount, descending),
                "updateBytes" => query.OrderByField(o => o.UpdateBytes, descending),
                "updateCount" => query.OrderByField(o => o.UpdateCount, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}