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

using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public static class RespChecks
    {
        public const string Source = "Resp";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Resp, "RESP cache metrics", true,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespConnectionMultiplexerMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("connected", FirstResponderMeasureKind.Latest,
                            "\"IsConnected\"::int"),
                        new FirstResponderMeasure("outstanding", FirstResponderMeasureKind.Maximum,
                            "\"TotalOutstanding\""),
                        new FirstResponderMeasure("failed", FirstResponderMeasureKind.Increase,
                            "\"ConnectionFailedCount\""),
                        new FirstResponderMeasure("internal", FirstResponderMeasureKind.Increase,
                            "\"InternalErrorCount\"")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.Connected", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                "A node is not connected to the cache",
                                "1 when a node was connected to the cache at its last sample in the window, otherwise 0."),
                            m => m.Of("connected")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OutstandingMaximum", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1000, "count",
                                "Cache commands are backing up",
                                "The most cache commands a node had sent or queued and not yet had answered, at a sample in the window."),
                            m => m.Of("outstanding")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.ConnectionFailures", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Cache connections failed",
                                "The number of times a connection from a node to the cache failed in the window."),
                            m => m.Of("failed")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.InternalErrors", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The cache client reported internal errors",
                                "The number of internal errors the cache client of a node reported in the window."),
                            m => m.Of("internal"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("used", FirstResponderMeasureKind.Maximum, "\"UsedMemoryBytes\""),
                        new FirstResponderMeasure("limit", FirstResponderMeasureKind.Maximum, "\"MaxMemoryBytes\""),
                        new FirstResponderMeasure("evicted", FirstResponderMeasureKind.Increase, "\"EvictedKeys\""),
                        new FirstResponderMeasure("blocked", FirstResponderMeasureKind.Maximum, "\"BlockedClients\"")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.MemoryShare", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 90, "percent",
                                "The cache is close to its memory limit",
                                "The most memory the cache used at a sample in the window as a share of its limit, where it has one."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("used"), m.Of("limit"), 1)),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.EvictedKeys", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The cache evicted keys",
                                "The number of keys the cache evicted for want of memory in the window. Evicted state is recomputed or lost."),
                            m => m.Of("evicted")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.BlockedClientsMaximum", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 50, "count",
                                "Cache clients are blocked",
                                "The most clients blocked waiting on the cache at a sample in the window."),
                            m => m.Of("blocked"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespSlowOperation", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("slow", FirstResponderMeasureKind.Count)
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.SlowOperations", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 10, "count",
                                "The cache logged slow commands",
                                "The number of commands the cache logged as slow in the window."),
                            m => m.Of("slow"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespConnectionEvent", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("events", FirstResponderMeasureKind.Count)
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.ConnectionEvents", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Cache connections dropped or were restored",
                                "The number of cache connection failures and restorations a node recorded in the window."),
                            m => m.Of("events"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespOrchestratorQuorum", "CreatedDate", [],
                    [
                        new FirstResponderMeasure("enabled", FirstResponderMeasureKind.Maximum, "\"Enabled\"::int")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorEnabled", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                "No instance has RESP high availability enabled",
                                "1 when any instance had the RESP orchestrator switched on for a store it could manage at a sample in the window, otherwise 0."),
                            m => m.Of("enabled"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespOrchestratorQuorum", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("leader", FirstResponderMeasureKind.Latest,
                            "(\"LeaderInstance\" IS NOT NULL)::int"),
                        new FirstResponderMeasure("etcd", FirstResponderMeasureKind.Latest, "\"EtcdQuorumMet\"::int"),
                        new FirstResponderMeasure("observers", FirstResponderMeasureKind.Latest,
                            "\"ObserverQuorumMet\"::int"),
                        new FirstResponderMeasure("exposed", FirstResponderMeasureKind.Latest,
                            "(\"RedundancyId\" IN (3, 4))::int"),
                        new FirstResponderMeasure("lag", FirstResponderMeasureKind.Maximum,
                            "\"MaximumReplicaLagBytes\"")
                    ], "\"Enabled\" AND \"ModeId\" = 1"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorLeader", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                "No RESP orchestrator leader",
                                "1 when an instance saw a leader at its last sample in the window, otherwise 0. Without a leader nothing forms or repairs the store."),
                            m => m.Of("leader")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorEtcdQuorum", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                "RESP orchestrator etcd quorum is not met",
                                "1 when an instance had etcd quorum at its last sample in the window, otherwise 0. Without it no failover can happen."),
                            m => m.Of("etcd")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorObserverQuorum", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                "RESP orchestrator observer quorum is not met",
                                "1 when enough observers were live to declare a primary dead at the last sample of an instance in the window, otherwise 0."),
                            m => m.Of("observers")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorRedundancyNone", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The cache has no redundancy",
                                "1 when an instance saw no replica able to take over, or no primary, at its last sample in the window, otherwise 0."),
                            m => m.Of("exposed")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorReplicaLagBytes", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1048576, "bytes",
                                "A cache replica is lagging",
                                "The largest number of bytes a replica was behind the primary at a sample of an instance in the window."),
                            m => m.Of("lag"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("RespOrchestratorEvent", "OccurredDate", [],
                    [
                        new FirstResponderMeasure("failovers", FirstResponderMeasureKind.CountWhere,
                            "\"EventTypeId\" = 6"),
                        new FirstResponderMeasure("loss", FirstResponderMeasureKind.Sum,
                            "CASE WHEN \"EventTypeId\" = 7 THEN COALESCE(\"EstimatedLossBytes\", 0) ELSE 0 END"),
                        new FirstResponderMeasure("withheld", FirstResponderMeasureKind.CountWhere,
                            "\"EventTypeId\" = 5")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorFailovers", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The cache failed over",
                                "The number of failovers the RESP orchestrator started in the window."),
                            m => m.Of("failovers")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorEstimatedLossBytes", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "bytes",
                                "A cache failover lost writes",
                                "The estimated number of bytes of writes lost by the failovers completed in the window."),
                            m => m.Of("loss")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Resp.OrchestratorFailoverWithheld", FirstResponderFamily.Resp,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "A cache failover was withheld",
                                "The number of times the RESP orchestrator held back from a failover in the window."),
                            m => m.Of("withheld"))
                    ])
            ]);
        }
    }
}