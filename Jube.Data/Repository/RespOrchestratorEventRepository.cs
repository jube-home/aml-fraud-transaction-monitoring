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
    public class RespOrchestratorEventRepository(DbContext dbContext)
    {
        public async Task<RespOrchestratorEvent> InsertAsync(RespOrchestratorEvent model,
            CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<IEnumerable<RespOrchestratorEvent>> GetLastAsync(int take, DateTime? from, DateTime? to,
            int? eventTypeId, int? partyId, string search, double? samplePercentage, string sortField,
            string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, eventTypeId, partyId, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, int? eventTypeId, int? partyId, string search,
            double? samplePercentage,
            CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, eventTypeId, partyId, search, samplePercentage).CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, int? eventTypeId,
            int? partyId, string search,
            double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            var rows = await BuildFilteredQuery(from, to, eventTypeId, partyId, search, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["estimatedLossBytes"] =
                [
                    .. rows.Where(w => w.EstimatedLossBytes.HasValue)
                        .Select(s => (double)s.EstimatedLossBytes!.Value)
                ]
            });
        }

        private IQueryable<RespOrchestratorEvent> BuildFilteredQuery(DateTime? from, DateTime? to, int? eventTypeId,
            int? partyId, string search,
            double? samplePercentage)
        {
            var query = dbContext.RespOrchestratorEvent.AsQueryable();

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

            if (partyId is { } partyIdValue)
            {
                query = query.Where(w => w.PartyId == partyIdValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.Instance != null && w.Instance.ToLower().Contains(lowerSearch)) ||
                    (w.ClusterName != null && w.ClusterName.ToLower().Contains(lowerSearch)) ||
                    (w.NodeEndpoint != null && w.NodeEndpoint.ToLower().Contains(lowerSearch)) ||
                    (w.NodeKey != null && w.NodeKey.ToLower().Contains(lowerSearch)) ||
                    (w.PreviousValue != null && w.PreviousValue.ToLower().Contains(lowerSearch)) ||
                    (w.NewValue != null && w.NewValue.ToLower().Contains(lowerSearch)) ||
                    (w.Detail != null && w.Detail.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<RespOrchestratorEvent> ApplySort(IQueryable<RespOrchestratorEvent> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "occurredDate" => query.OrderByField(o => o.OccurredDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "clusterName" => query.OrderByField(o => o.ClusterName, descending),
                "term" => query.OrderByField(o => o.Term, descending),
                "eventTypeName" => query.OrderByField(o => o.EventTypeId, descending),
                "nodeEndpoint" => query.OrderByField(o => o.NodeEndpoint, descending),
                "nodeKey" => query.OrderByField(o => o.NodeKey, descending),
                "previousValue" => query.OrderByField(o => o.PreviousValue, descending),
                "newValue" => query.OrderByField(o => o.NewValue, descending),
                "reasonName" => query.OrderByField(o => o.ReasonId, descending),
                "partyName" => query.OrderByField(o => o.PartyId, descending),
                "evidenceName" => query.OrderByField(o => o.EvidenceId, descending),
                "degradedQuorum" => query.OrderByField(o => o.DegradedQuorum, descending),
                "candidateOffset" => query.OrderByField(o => o.CandidateOffset, descending),
                "lastPrimaryOffset" => query.OrderByField(o => o.LastPrimaryOffset, descending),
                "estimatedLossBytes" => query.OrderByField(o => o.EstimatedLossBytes, descending),
                "detail" => query.OrderByField(o => o.Detail, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}