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
    public class RespOrchestratorQuorumRepository(DbContext dbContext)
    {
        public async Task<RespOrchestratorQuorum> InsertAsync(RespOrchestratorQuorum model,
            CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<IEnumerable<RespOrchestratorQuorum>> GetLastAsync(int take, DateTime? from, DateTime? to,
            int? modeId, int? redundancyId, int? quorumStateId, string search, double? samplePercentage,
            string sortField, string sortDirection,
            CancellationToken token = default)
        {
            var query = BuildFilteredQuery(from, to, modeId, redundancyId, quorumStateId, search, samplePercentage);

            return await ApplySort(query, sortField, sortDirection)
                .Take(take)
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountAsync(DateTime? from, DateTime? to, int? modeId, int? redundancyId, int? quorumStateId,
            string search, double? samplePercentage,
            CancellationToken token = default)
        {
            return BuildFilteredQuery(from, to, modeId, redundancyId, quorumStateId, search, samplePercentage)
                .CountAsync(token);
        }

        public async Task<PayloadStatistics> GetStatisticsAsync(DateTime? from, DateTime? to, int? modeId,
            int? redundancyId, int? quorumStateId, string search,
            double? samplePercentage, int statisticsCap, CancellationToken token = default)
        {
            var rows = await BuildFilteredQuery(from, to, modeId, redundancyId, quorumStateId, search, samplePercentage)
                .OrderByDescending(o => o.Id)
                .Take(SummaryStatistics.Cap(statisticsCap))
                .ToBoundedListAsync(dbContext, token: token).ConfigureAwait(false);

            return SummaryStatistics.Build(new Dictionary<string, double[]>
            {
                ["etcdMembersHealthy"] =
                [
                    .. rows.Where(w => w.EtcdMembersHealthy.HasValue)
                        .Select(s => (double)s.EtcdMembersHealthy!.Value)
                ],
                ["observersLive"] =
                [
                    .. rows.Where(w => w.ObserversLive.HasValue)
                        .Select(s => (double)s.ObserversLive!.Value)
                ],
                ["observersReportingPrimaryUnreachable"] =
                [
                    .. rows.Where(w => w.ObserversReportingPrimaryUnreachable.HasValue)
                        .Select(s => (double)s.ObserversReportingPrimaryUnreachable!.Value)
                ],
                ["nodesReachable"] =
                [
                    .. rows.Where(w => w.NodesReachable.HasValue)
                        .Select(s => (double)s.NodesReachable!.Value)
                ],
                ["replicasAttached"] =
                [
                    .. rows.Where(w => w.ReplicasAttached.HasValue)
                        .Select(s => (double)s.ReplicasAttached!.Value)
                ],
                ["maximumReplicaLagBytes"] =
                [
                    .. rows.Where(w => w.MaximumReplicaLagBytes.HasValue)
                        .Select(s => (double)s.MaximumReplicaLagBytes!.Value)
                ]
            });
        }

        private IQueryable<RespOrchestratorQuorum> BuildFilteredQuery(DateTime? from, DateTime? to, int? modeId,
            int? redundancyId, int? quorumStateId, string search,
            double? samplePercentage)
        {
            var query = dbContext.RespOrchestratorQuorum.AsQueryable();

            if (from is { } fromValue)
            {
                query = query.Where(w => w.CreatedDate >= fromValue);
            }

            if (to is { } toValue)
            {
                query = query.Where(w => w.CreatedDate <= toValue);
            }

            if (modeId is { } modeIdValue)
            {
                query = query.Where(w => w.ModeId == modeIdValue);
            }

            if (redundancyId is { } redundancyIdValue)
            {
                query = query.Where(w => w.RedundancyId == redundancyIdValue);
            }

            if (quorumStateId is { } quorumStateIdValue)
            {
                query = query.Where(w => w.QuorumStateId == quorumStateIdValue);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowerSearch = search.ToLowerInvariant();

                query = query.Where(w =>
                    (w.Instance != null && w.Instance.ToLower().Contains(lowerSearch)) ||
                    (w.ClusterName != null && w.ClusterName.ToLower().Contains(lowerSearch)) ||
                    (w.LeaderInstance != null && w.LeaderInstance.ToLower().Contains(lowerSearch)) ||
                    (w.PrimaryEndpoint != null && w.PrimaryEndpoint.ToLower().Contains(lowerSearch)));
            }

            if (samplePercentage is { } samplePercentageValue)
            {
                query = query.Where(w => RandomSample.Predicate(samplePercentageValue));
            }

            return query;
        }

        private static IOrderedQueryable<RespOrchestratorQuorum> ApplySort(IQueryable<RespOrchestratorQuorum> query,
            string sortField, string sortDirection)
        {
            var descending = DynamicOrdering.IsDescending(sortDirection);

            return sortField switch
            {
                "createdDate" => query.OrderByField(o => o.CreatedDate, descending),
                "instance" => query.OrderByField(o => o.Instance, descending),
                "clusterName" => query.OrderByField(o => o.ClusterName, descending),
                "enabled" => query.OrderByField(o => o.Enabled, descending),
                "topologyKindName" => query.OrderByField(o => o.TopologyKindId, descending),
                "modeName" => query.OrderByField(o => o.ModeId, descending),
                "isLeader" => query.OrderByField(o => o.IsLeader, descending),
                "leaderInstance" => query.OrderByField(o => o.LeaderInstance, descending),
                "term" => query.OrderByField(o => o.Term, descending),
                "etcdReachable" => query.OrderByField(o => o.EtcdReachable, descending),
                "etcdMembersConfigured" => query.OrderByField(o => o.EtcdMembersConfigured, descending),
                "etcdMembersHealthy" => query.OrderByField(o => o.EtcdMembersHealthy, descending),
                "etcdQuorumMet" => query.OrderByField(o => o.EtcdQuorumMet, descending),
                "observerRoster" => query.OrderByField(o => o.ObserverRoster, descending),
                "observersLive" => query.OrderByField(o => o.ObserversLive, descending),
                "observerQuorumRequired" => query.OrderByField(o => o.ObserverQuorumRequired, descending),
                "observerQuorumBasisName" => query.OrderByField(o => o.ObserverQuorumBasisId, descending),
                "observerQuorumMet" => query.OrderByField(o => o.ObserverQuorumMet, descending),
                "observersReportingPrimaryUnreachable" => query.OrderByField(
                    o => o.ObserversReportingPrimaryUnreachable, descending),
                "primaryEndpoint" => query.OrderByField(o => o.PrimaryEndpoint, descending),
                "primaryReachable" => query.OrderByField(o => o.PrimaryReachable, descending),
                "evidenceName" => query.OrderByField(o => o.EvidenceId, descending),
                "nodesConfigured" => query.OrderByField(o => o.NodesConfigured, descending),
                "nodesReachable" => query.OrderByField(o => o.NodesReachable, descending),
                "replicasAttached" => query.OrderByField(o => o.ReplicasAttached, descending),
                "redundancyName" => query.OrderByField(o => o.RedundancyId, descending),
                "maximumReplicaLagBytes" => query.OrderByField(o => o.MaximumReplicaLagBytes, descending),
                "candidateEndpoint" => query.OrderByField(o => o.CandidateEndpoint, descending),
                "quorumStateName" => query.OrderByField(o => o.QuorumStateId, descending),
                null or "" => query.OrderByField(o => o.Id, true),
                _ => throw DynamicOrdering.NotAColumn(sortField)
            };
        }
    }
}