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
using Jube.Data.Helpers;
using Jube.Dto.Payload;
using LinqToDB.Async;
using Jube.Data.Repository.Models;

namespace Jube.Data.Repository
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using Poco;

    public class VisualisationRegistryDatasourceExecutionLogRepository(DbContext dbContext)
    {
        public async Task<VisualisationRegistryDatasourceExecutionLog> InsertAsync(
            VisualisationRegistryDatasourceExecutionLog model, CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<IEnumerable<VisualisationRegistryDatasourceExecutionLogRow>> GetLastAsync(int take,
            DateTime? from, DateTime? to,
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

            var records = entries.Select(s => (double)s.Records.GetValueOrDefault()).ToArray();

            var responseTime = entries.Select(s => (double)s.ResponseTime.GetValueOrDefault()).ToArray();

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["records"] = records,
                ["responseTime"] = responseTime
            });
        }

        private IQueryable<VisualisationRegistryDatasourceExecutionLogRow> BuildFilteredQuery(DateTime? from,
            DateTime? to, string search,
            double? samplePercentage)
        {
            var query =
                from l in dbContext.VisualisationRegistryDatasourceExecutionLog
                join d in dbContext.VisualisationRegistryDatasource on l.VisualisationRegistryDatasourceId equals d.Id
                    into datasources
                from d in datasources.DefaultIfEmpty()
                join v in dbContext.VisualisationRegistry on d.VisualisationRegistryId equals v.Id into dashboards
                from v in dashboards.DefaultIfEmpty()
                select new VisualisationRegistryDatasourceExecutionLogRow
                {
                    Id = l.Id,
                    CreatedDate = l.CreatedDate,
                    DatasourceName = d.Name,
                    DashboardName = v.Name,
                    CreatedUser = l.CreatedUser,
                    Outcome = l.Error == null || l.Error == string.Empty
                        ? 0
                        : l.Error.ToLower().Contains("timeout") || l.Error.ToLower().Contains("timed out")
                            ? 2
                            : 1,
                    Records = l.Records,
                    ResponseTime = l.ResponseTime,
                    Error = l.Error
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
                    w.DatasourceName.ToLower().Contains(term) || w.DashboardName.ToLower().Contains(term) ||
                    w.CreatedUser.ToLower().Contains(term));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<VisualisationRegistryDatasourceExecutionLogRow> ApplySort(
            IQueryable<VisualisationRegistryDatasourceExecutionLogRow> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "datasourceName" => query.OrderByField(o => o.DatasourceName, descending),
                "dashboardName" => query.OrderByField(o => o.DashboardName, descending),
                "createdUser" => query.OrderByField(o => o.CreatedUser, descending),
                "outcome" => query.OrderByField(o => o.Outcome, descending),
                "records" => query.OrderByField(o => o.Records, descending),
                "responseTime" => query.OrderByField(o => o.ResponseTime, descending),
                "error" => query.OrderByField(o => o.Error, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}