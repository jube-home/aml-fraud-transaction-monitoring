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

namespace Jube.Data.Query.GetRespMessageQueuePerformanceCounterListQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB.Async;
    using Models;
    using Poco;

    public class GetRespMessageQueuePerformanceCounterListQuery(DbContext dbContext, int? tenantRegistryId)
    {
        public async Task<GetRespMessageQueuePerformanceCounterListQueryDto> ExecuteAsync(
            bool includeAllTenants, int take, DateTime? from, DateTime? to, int? queueId,
            double? samplePercentage, int statisticsCap, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(includeAllTenants, from, to, queueId, samplePercentage);

            var rows = await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .Select(s => new RespMessageQueuePerformanceCounterRow(
                    s.Id, s.TenantRegistryId, s.EntityAnalysisModelId, s.EntityAnalysisModel.Name, s.QueueId, s.Depth,
                    s.Enqueued, s.Processed, s.Requeued, s.DeadLettered, s.Instance, s.CreatedDate))
                .ToListAsync(token).ConfigureAwait(false);

            var total = await BuildFilteredQuery(includeAllTenants, from, to, queueId, samplePercentage)
                .CountAsync(token).ConfigureAwait(false);

            var statisticsRows = await BuildFilteredQuery(includeAllTenants, from, to, queueId, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            var depth = statisticsRows.Select(s => (double)s.Depth.GetValueOrDefault()).ToArray();

            var enqueued = statisticsRows.Select(s => (double)s.Enqueued.GetValueOrDefault()).ToArray();

            var processed = statisticsRows.Select(s => (double)s.Processed.GetValueOrDefault()).ToArray();

            var requeued = statisticsRows.Select(s => (double)s.Requeued.GetValueOrDefault()).ToArray();

            var deadLettered = statisticsRows.Select(s => (double)s.DeadLettered.GetValueOrDefault()).ToArray();

            var statistics = SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["depth"] = depth,
                ["enqueued"] = enqueued,
                ["processed"] = processed,
                ["requeued"] = requeued,
                ["deadLettered"] = deadLettered
            });

            return new GetRespMessageQueuePerformanceCounterListQueryDto
            {
                Rows = rows,
                Total = total,
                Statistics = statistics
            };
        }

        private IQueryable<RespMessageQueuePerformanceCounter> BuildFilteredQuery(
            bool includeAllTenants, DateTime? from, DateTime? to, int? queueId, double? samplePercentage)
        {
            var query = dbContext.RespMessageQueuePerformanceCounter
                .Where(w => includeAllTenants || w.TenantRegistryId == tenantRegistryId);

            if (from is { } fromValue)
            {
                query = query.Where(w => w.CreatedDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.CreatedDate <= toValue);
            }

            if (queueId is { } queueIdValue)
            {
                query = query.Where(w => w.QueueId == queueIdValue);
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<RespMessageQueuePerformanceCounter> ApplySort(
            IQueryable<RespMessageQueuePerformanceCounter> query, string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "entityAnalysisModelName" => query.OrderByField(o => o.EntityAnalysisModel.Name, descending),
                "queueName" => query.OrderByField(o => o.QueueId, descending),
                "tenantRegistryId" => query.OrderByField(o => o.TenantRegistryId, descending),
                "depth" => query.OrderByField(o => o.Depth, descending),
                "enqueued" => query.OrderByField(o => o.Enqueued, descending),
                "processed" => query.OrderByField(o => o.Processed, descending),
                "requeued" => query.OrderByField(o => o.Requeued, descending),
                "deadLettered" => query.OrderByField(o => o.DeadLettered, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}