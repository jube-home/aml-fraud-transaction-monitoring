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
    public class RespOrchestratorStatusRepository(DbContext dbContext)
    {
        public async Task<RespOrchestratorStatus> InsertAsync(RespOrchestratorStatus model,
            CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<IEnumerable<RespOrchestratorStatus>> GetLastAsync(int take, DateTime? from, DateTime? to,
            int? roleId, string search, double? samplePercentage, string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, roleId, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, int? roleId, string search, double? samplePercentage,
            CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, roleId, search, samplePercentage).CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, int? roleId,
            string search,
            double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            var rows = await BuildFilteredQuery(from, to, roleId, search, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["lagBytes"] =
                [
                    .. rows.Where(w => w.LagBytes.HasValue)
                        .Select(s => (double)s.LagBytes!.Value)
                ]
            });
        }

        private IQueryable<RespOrchestratorStatus> BuildFilteredQuery(DateTime? from, DateTime? to, int? roleId,
            string search,
            double? samplePercentage)
        {
            var query = dbContext.RespOrchestratorStatus.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.CreatedDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.CreatedDate <= toValue);
            }

            if (roleId is { } roleIdValue)
            {
                query = query.Where(w => w.RoleId == roleIdValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.Instance != null && w.Instance.ToLower().Contains(lowerSearch)) ||
                    (w.ClusterName != null && w.ClusterName.ToLower().Contains(lowerSearch)) ||
                    (w.NodeEndpoint != null && w.NodeEndpoint.ToLower().Contains(lowerSearch)) ||
                    (w.NodeKey != null && w.NodeKey.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<RespOrchestratorStatus> ApplySort(IQueryable<RespOrchestratorStatus> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "clusterName" => query.OrderByField(o => o.ClusterName, descending),
                "term" => query.OrderByField(o => o.Term, descending),
                "nodeEndpoint" => query.OrderByField(o => o.NodeEndpoint, descending),
                "nodeKey" => query.OrderByField(o => o.NodeKey, descending),
                "roleName" => query.OrderByField(o => o.RoleId, descending),
                "reachable" => query.OrderByField(o => o.Reachable, descending),
                "generation" => query.OrderByField(o => o.Generation, descending),
                "replicationOffset" => query.OrderByField(o => o.ReplicationOffset, descending),
                "lagBytes" => query.OrderByField(o => o.LagBytes, descending),
                "primaryLinkUp" => query.OrderByField(o => o.PrimaryLinkUp, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}