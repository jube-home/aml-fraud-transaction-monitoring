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
using Jube.Data.Helpers;
using Jube.Dto.Payload;
using LinqToDB.Async;
using Jube.Data.Repository.Models;

namespace Jube.Data.Repository
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using Poco;

    public class CachePayloadLatestRemovalBatchRepository(DbContext dbContext)
    {
        public async Task<CachePayloadLatestRemovalBatch> InsertAsync(CachePayloadLatestRemovalBatch model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task FinishAsync(long cachePayloadRemovalBatchId, CancellationToken token = default)
        {
            return dbContext.CachePayloadLatestRemovalBatch
                .Where(d => d.Id == cachePayloadRemovalBatchId)
                .Set(s => s.FinishedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<CachePayloadLatestRemovalBatchRow>> GetLastAsync(int take, DateTime? from,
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

            var expiredSortedSetCount =
                entries.Select(s => (double)s.ExpiredSortedSetCount.GetValueOrDefault()).ToArray();

            var durationMilliseconds = entries.Where(s => s.DurationMilliseconds.HasValue)
                .Select(s => (double)s.DurationMilliseconds!.Value).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["expiredSortedSetCount"] = expiredSortedSetCount,
                ["durationMilliseconds"] = durationMilliseconds
            });
        }

        private IQueryable<CachePayloadLatestRemovalBatchRow> BuildFilteredQuery(DateTime? from, DateTime? to,
            string search,
            double? samplePercentage)
        {
            var query =
                from b in dbContext.CachePayloadLatestRemovalBatch
                join m in dbContext.EntityAnalysisModel on b.EntityAnalysisModelGuid equals m.Guid into models
                from m in models.Where(m => m.Deleted == 0 || m.Deleted == null).DefaultIfEmpty()
                select new CachePayloadLatestRemovalBatchRow
                {
                    Id = b.Id,
                    CreatedDate = b.CreatedDate,
                    ModelName = m.Name,
                    EntityAnalysisModelGuid = b.EntityAnalysisModelGuid,
                    Key = b.Key,
                    ReferenceDate = b.ReferenceDate,
                    ExpiredSortedSetCount = b.ExpiredSortedSetCount,
                    FirstExpiredSortedSetReferenceDate = b.FirstExpiredSortedSetReferenceDate,
                    LastExpiredSortedSetReferenceDate = b.LastExpiredSortedSetReferenceDate,
                    FinishedDate = b.FinishedDate,
                    DurationMilliseconds = b.FinishedDate == null || b.CreatedDate == null
                        ? null
                        : Sql.DateDiff(Sql.DateParts.Millisecond, b.CreatedDate.Value, b.FinishedDate.Value)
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

                query = query.Where(w =>
                    w.ModelName.ToLower().Contains(term) || w.Key.ToLower().Contains(term) ||
                    w.EntityAnalysisModelGuid.ToString().ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<CachePayloadLatestRemovalBatchRow> ApplySort(
            IQueryable<CachePayloadLatestRemovalBatchRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "modelName" => query.OrderByField(o => o.ModelName, descending),
                "key" => query.OrderByField(o => o.Key, descending),
                "referenceDate" => query.OrderByField(o => o.ReferenceDate, descending),
                "expiredSortedSetCount" => query.OrderByField(o => o.ExpiredSortedSetCount, descending),
                "firstExpiredSortedSetReferenceDate" => query.OrderByField(o => o.FirstExpiredSortedSetReferenceDate,
                    descending),
                "lastExpiredSortedSetReferenceDate" => query.OrderByField(o => o.LastExpiredSortedSetReferenceDate,
                    descending),
                "finishedDate" => query.OrderByField(o => o.FinishedDate, descending),
                "durationMilliseconds" => query.OrderByField(o => o.DurationMilliseconds, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}