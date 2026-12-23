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

    public class HashCacheAssemblyInstanceJournalRepository(DbContext dbContext)
    {
        public async Task<HashCacheAssemblyInstanceJournal> InsertAsync(HashCacheAssemblyInstanceJournal model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<IEnumerable<HashCacheAssemblyInstanceJournalRow>> GetLastAsync(int take, DateTime? from,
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

            var count = entries.Select(s => (double)s.Count.GetValueOrDefault()).ToArray();

            var bytes = entries.Select(s => (double)s.Bytes.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["count"] = count,
                ["bytes"] = bytes
            });
        }

        private IQueryable<HashCacheAssemblyInstanceJournalRow> BuildFilteredQuery(DateTime? from, DateTime? to,
            string search,
            double? samplePercentage)
        {
            var query =
                from j in dbContext.HashCacheAssemblyInstanceJournal
                join i in dbContext.HashCacheAssemblyInstance on j.HashCacheAssemblyInstanceId equals i.Id into
                    instances
                from i in instances.DefaultIfEmpty()
                select new HashCacheAssemblyInstanceJournalRow
                {
                    Id = j.Id,
                    CreatedDate = j.CreatedDate,
                    Instance = i.Instance,
                    Count = j.Count,
                    Bytes = j.Bytes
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

        private static IOrderedQueryable<HashCacheAssemblyInstanceJournalRow> ApplySort(
            IQueryable<HashCacheAssemblyInstanceJournalRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "count" => query.OrderByField(o => o.Count, descending),
                "bytes" => query.OrderByField(o => o.Bytes, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}