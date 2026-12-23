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

    public class LocalCacheInstanceKeyRepository(DbContext dbContext)
    {
        public async Task<LocalCacheInstanceKey> InsertAsync(LocalCacheInstanceKey model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<IEnumerable<LocalCacheInstanceKeyRow>> GetLastAsync(int take, DateTime? from, DateTime? to,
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

            var requests = entries.Select(s => (double)s.Requests.GetValueOrDefault()).ToArray();

            var misses = entries.Select(s => (double)s.Misses.GetValueOrDefault()).ToArray();

            var unpackResponseTime = entries.Select(s => (double)s.UnpackResponseTime.GetValueOrDefault()).ToArray();

            var hashSetSubscriptions =
                entries.Select(s => (double)s.HashSetSubscriptions.GetValueOrDefault()).ToArray();

            var hashRemove = entries.Select(s => (double)s.HashRemove.GetValueOrDefault()).ToArray();

            var hashRemoveMiss = entries.Select(s => (double)s.HashRemoveMiss.GetValueOrDefault()).ToArray();

            var hashRemoveSubscription =
                entries.Select(s => (double)s.HashRemoveSubscription.GetValueOrDefault()).ToArray();

            var hashRemoveSubscriptionMiss =
                entries.Select(s => (double)s.HashRemoveSubscriptionMiss.GetValueOrDefault()).ToArray();

            var dualMiss = entries.Select(s => (double)s.DualMiss.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["requests"] = requests,
                ["misses"] = misses,
                ["unpackResponseTime"] = unpackResponseTime,
                ["hashSetSubscriptions"] = hashSetSubscriptions,
                ["hashRemove"] = hashRemove,
                ["hashRemoveMiss"] = hashRemoveMiss,
                ["hashRemoveSubscription"] = hashRemoveSubscription,
                ["hashRemoveSubscriptionMiss"] = hashRemoveSubscriptionMiss,
                ["dualMiss"] = dualMiss
            });
        }

        private IQueryable<LocalCacheInstanceKeyRow> BuildFilteredQuery(DateTime? from, DateTime? to, string search,
            double? samplePercentage)
        {
            var query =
                from k in dbContext.LocalCacheInstanceKey
                join i in dbContext.LocalCacheInstance on k.LocalCacheInstanceId equals i.Id into instances
                from i in instances.DefaultIfEmpty()
                select new LocalCacheInstanceKeyRow
                {
                    Id = k.Id,
                    CreatedDate = k.CreatedDate,
                    Instance = i.Instance,
                    Key = k.Key,
                    Requests = k.Requests,
                    Misses = k.Misses,
                    UnpackResponseTime = k.UnpackResponseTime,
                    HashSetSubscriptions = k.HashSetSubscriptions,
                    HashRemove = k.HashRemove,
                    HashRemoveMiss = k.HashRemoveMiss,
                    HashRemoveSubscription = k.HashRemoveSubscription,
                    HashRemoveSubscriptionMiss = k.HashRemoveSubscriptionMiss,
                    DualMiss = k.DualMiss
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

                query = query.Where(w => w.Instance.ToLower().Contains(term) || w.Key.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<LocalCacheInstanceKeyRow> ApplySort(IQueryable<LocalCacheInstanceKeyRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "key" => query.OrderByField(o => o.Key, descending),
                "requests" => query.OrderByField(o => o.Requests, descending),
                "misses" => query.OrderByField(o => o.Misses, descending),
                "unpackResponseTime" => query.OrderByField(o => o.UnpackResponseTime, descending),
                "hashSetSubscriptions" => query.OrderByField(o => o.HashSetSubscriptions, descending),
                "hashRemove" => query.OrderByField(o => o.HashRemove, descending),
                "hashRemoveMiss" => query.OrderByField(o => o.HashRemoveMiss, descending),
                "hashRemoveSubscription" => query.OrderByField(o => o.HashRemoveSubscription, descending),
                "hashRemoveSubscriptionMiss" => query.OrderByField(o => o.HashRemoveSubscriptionMiss, descending),
                "dualMiss" => query.OrderByField(o => o.DualMiss, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}