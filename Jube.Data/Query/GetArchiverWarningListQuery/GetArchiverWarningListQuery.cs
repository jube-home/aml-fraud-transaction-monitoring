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

namespace Jube.Data.Query.GetArchiverWarningListQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB.Async;
    using Poco;

    public class GetArchiverWarningListQuery(DbContext dbContext, int? tenantRegistryId)
    {
        public async Task<GetArchiverWarningListQueryDto> ExecuteAsync(bool includeAllTenants, int take,
            DateTime? from, DateTime? to, int? stageId, double? samplePercentage, int statisticsCap,
            string sortField, string sortDirection, CancellationToken token = default)
        {
            var rows = await ApplySort(BuildFilteredQuery(includeAllTenants, from, to, stageId, samplePercentage),
                    sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);

            var total = await BuildFilteredQuery(includeAllTenants, from, to, stageId, samplePercentage)
                .CountAsync(token).ConfigureAwait(false);

            var durationMicroseconds = await BuildFilteredQuery(includeAllTenants, from, to, stageId,
                    samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .Select(s => (double)s.DurationMicroseconds.GetValueOrDefault())
                .ToBoundedArrayAsync(dbContext, token: token).ConfigureAwait(false);

            var statistics = SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["durationMicroseconds"] = durationMicroseconds
            });

            return new GetArchiverWarningListQueryDto
            {
                Rows = rows,
                Total = total,
                Statistics = statistics
            };
        }

        private IQueryable<ArchiverWarning> BuildFilteredQuery(bool includeAllTenants, DateTime? from,
            DateTime? to, int? stageId, double? samplePercentage)
        {
            var query = dbContext.ArchiverWarning
                .Where(w => includeAllTenants || w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId);

            if (from is { } fromValue)
            {
                query = query.Where(w => w.OccurredDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.OccurredDate <= toValue);
            }

            if (stageId is { } stageIdValue)
            {
                query = query.Where(w => w.StageId == stageIdValue);
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<ArchiverWarning> ApplySort(
            IQueryable<ArchiverWarning> query, string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                "entityAnalysisModelName" => query.OrderByField(o => o.EntityAnalysisModelName, descending),
                "stageName" => query.OrderByField(o => o.StageId, descending),
                "durationMicroseconds" => query.OrderByField(o => o.DurationMicroseconds, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}