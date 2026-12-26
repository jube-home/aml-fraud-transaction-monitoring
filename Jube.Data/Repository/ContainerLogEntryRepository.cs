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
    public class ContainerLogEntryRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<ContainerLogEntry> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<IEnumerable<ContainerLogEntry>> GetLastAsync(int take, DateTime? from, DateTime? to,
            int? streamTypeId, string search, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, streamTypeId, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, int? streamTypeId, string search,
            double? samplePercentage, CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, streamTypeId, search, samplePercentage).CountAsync(token);
        }

        public Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, int? streamTypeId,
            string search, double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            return Task.FromResult(new PayloadStatistics(new Dictionary<string, ColumnStatistics>()));
        }

        private IQueryable<ContainerLogEntry> BuildFilteredQuery(DateTime? from, DateTime? to, int? streamTypeId,
            string search, double? samplePercentage)
        {
            var query = dbContext.ContainerLogEntry.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.OccurredDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.OccurredDate <= toValue);
            }

            if (streamTypeId is { } streamTypeIdValue)
            {
                query = query.Where(w => w.StreamTypeId == streamTypeIdValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.ContainerName != null && w.ContainerName.ToLower().Contains(lowerSearch)) ||
                    (w.Message != null && w.Message.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<ContainerLogEntry> ApplySort(IQueryable<ContainerLogEntry> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "containerName" => query.OrderByField(o => o.ContainerName, descending),
                "streamTypeName" => query.OrderByField(o => o.StreamTypeId, descending),
                "message" => query.OrderByField(o => o.Message, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}