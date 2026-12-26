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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class PatroniClusterEventRepository(DbContext dbContext)
    {
        public async Task<PatroniClusterEvent> InsertAsync(PatroniClusterEvent model,
            CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<IEnumerable<PatroniClusterEvent>> GetLastAsync(int take, DateTime? from, DateTime? to,
            int? eventTypeId, string search, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, eventTypeId, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, int? eventTypeId, string search,
            double? samplePercentage, CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, eventTypeId, search, samplePercentage).CountAsync(token);
        }

        public Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, int? eventTypeId,
            string search, double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            return Task.FromResult(new PayloadStatistics(new Dictionary<string, ColumnStatistics>()));
        }

        private IQueryable<PatroniClusterEvent> BuildFilteredQuery(DateTime? from, DateTime? to, int? eventTypeId,
            string search, double? samplePercentage)
        {
            var query = dbContext.PatroniClusterEvent.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.OccurredDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.OccurredDate <= toValue);
            }

            if (eventTypeId is { } eventTypeIdValue)
            {
                query = query.Where(w => w.EventTypeId == eventTypeIdValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.Scope != null && w.Scope.ToLower().Contains(lowerSearch)) ||
                    (w.Name != null && w.Name.ToLower().Contains(lowerSearch)) ||
                    (w.PreviousValue != null && w.PreviousValue.ToLower().Contains(lowerSearch)) ||
                    (w.NewValue != null && w.NewValue.ToLower().Contains(lowerSearch)) ||
                    (w.Reason != null && w.Reason.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<PatroniClusterEvent> ApplySort(IQueryable<PatroniClusterEvent> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "scope" => query.OrderByField(o => o.Scope, descending),
                "name" => query.OrderByField(o => o.Name, descending),
                "eventTypeName" => query.OrderByField(o => o.EventTypeId, descending),
                "previousValue" => query.OrderByField(o => o.PreviousValue, descending),
                "newValue" => query.OrderByField(o => o.NewValue, descending),
                "reason" => query.OrderByField(o => o.Reason, descending),
                "timelineId" => query.OrderByField(o => o.TimelineId, descending),
                "lsnBytes" => query.OrderByField(o => o.LsnBytes, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}