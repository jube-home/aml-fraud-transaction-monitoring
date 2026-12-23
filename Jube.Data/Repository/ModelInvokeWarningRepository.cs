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
    public class ModelInvokeWarningRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<ModelInvokeWarning> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<IEnumerable<ModelInvokeWarning>> GetLastAsync(int take, DateTime? from, DateTime? to,
            Guid? entityAnalysisModelGuid, string search, double? samplePercentage, string sortField,
            string sortDirection, int? restrictToTenantRegistryId = null, CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, entityAnalysisModelGuid, search, samplePercentage,
                restrictToTenantRegistryId);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, Guid? entityAnalysisModelGuid, string search,
            double? samplePercentage, int? restrictToTenantRegistryId = null, CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, entityAnalysisModelGuid, search, samplePercentage,
                    restrictToTenantRegistryId)
                .CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to,
            Guid? entityAnalysisModelGuid, string search, double? samplePercentage, int statisticsCap,
            int? restrictToTenantRegistryId = null, CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, entityAnalysisModelGuid, search, samplePercentage,
                    restrictToTenantRegistryId)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap));

            var rows = await query.ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            var elapsedMicroseconds = rows.Select(s => (double)s.ElapsedMicroseconds.GetValueOrDefault())
                .ToArray();

            var sinceLastEntryMicroseconds = rows
                .Select(s => (double)s.SinceLastEntryMicroseconds.GetValueOrDefault())
                .ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["elapsedMicroseconds"] = elapsedMicroseconds,
                ["sinceLastEntryMicroseconds"] = sinceLastEntryMicroseconds
            });
        }

        private IQueryable<ModelInvokeWarning> BuildFilteredQuery(DateTime? from, DateTime? to,
            Guid? entityAnalysisModelGuid, string search, double? samplePercentage,
            int? restrictToTenantRegistryId = null)
        {
            var query = dbContext.ModelInvokeWarning.AsQueryable();

            if (restrictToTenantRegistryId.HasValue)
            {
                var tenantRegistryId = restrictToTenantRegistryId.Value;

                query = query.Where(w => !dbContext.EntityAnalysisModel.Any(m =>
                    m.Guid == w.EntityAnalysisModelGuid && m.TenantRegistryId != tenantRegistryId));
            }

            if (from is { } fromValue)
            {
                query = query.Where(w => w.OccurredDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.OccurredDate <= toValue);
            }

            if (entityAnalysisModelGuid is { } entityAnalysisModelGuidValue)
            {
                query = query.Where(w => w.EntityAnalysisModelGuid == entityAnalysisModelGuidValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.EntityAnalysisModelName != null && w.EntityAnalysisModelName.ToLower().Contains(lowerSearch)) ||
                    (w.Message != null && w.Message.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<ModelInvokeWarning> ApplySort(
            IQueryable<ModelInvokeWarning> query, string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                "entityAnalysisModelName" => query.OrderByField(o => o.EntityAnalysisModelName, descending),
                "message" => query.OrderByField(o => o.Message, descending),
                "elapsedMicroseconds" => query.OrderByField(o => o.ElapsedMicroseconds, descending),
                "sinceLastEntryMicroseconds" => query.OrderByField(o => o.SinceLastEntryMicroseconds, descending),
                "threadId" => query.OrderByField(o => o.ThreadId, descending),
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}