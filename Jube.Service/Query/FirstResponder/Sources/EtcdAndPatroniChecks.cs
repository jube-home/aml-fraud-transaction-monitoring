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
    public static class EtcdAndPatroniChecks
    {
        public const string Source = "EtcdAndPatroni";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.EtcdAndPatroni, "etcd and Patroni statuses",
                false,
                [
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("EtcdMemberStatus", "CreatedDate", ["\"Name\""],
                        [
                            new FirstResponderMeasure("healthy", FirstResponderMeasureKind.Latest, "\"HealthOk\"::int"),
                            new FirstResponderMeasure("leader", FirstResponderMeasureKind.Latest, "\"HasLeader\"::int"),
                            new FirstResponderMeasure("changes", FirstResponderMeasureKind.Increase,
                                "\"LeaderChangesTotal\""),
                            new FirstResponderMeasure("alarms", FirstResponderMeasureKind.Latest, "\"AlarmCount\""),
                            new FirstResponderMeasure("failed", FirstResponderMeasureKind.Increase,
                                "\"ProposalsFailedTotal\""),
                            new FirstResponderMeasure("fsync", FirstResponderMeasureKind.Maximum,
                                "\"WalFsyncAvgMicroseconds\""),
                            new FirstResponderMeasure("size", FirstResponderMeasureKind.Maximum, "\"DbSizeBytes\""),
                            new FirstResponderMeasure("noSpace", FirstResponderMeasureKind.Latest,
                                "(COALESCE(\"Alarms\", '') LIKE '%NOSPACE%')::int")
                        ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdMemberHealthy",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                    "An etcd member is unhealthy",
                                    "1 when an etcd member reported itself healthy at its last sample in the window, otherwise 0."),
                                m => m.Of("healthy")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdHasLeader",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Below, 1, "count",
                                    "An etcd member sees no leader",
                                    "1 when an etcd member could see a leader at its last sample in the window, otherwise 0. Without a leader the cluster cannot decide which database node is primary."),
                                m => m.Of("leader")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdLeaderChanges",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "The etcd leader changed",
                                    "The number of times an etcd member saw the leader change in the window."),
                                m => m.Of("changes")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdAlarms",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "etcd has raised an alarm",
                                    "The number of alarms an etcd member had raised at its last sample in the window."),
                                m => m.Of("alarms")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdNoSpaceAlarm",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "etcd is out of space and refusing writes",
                                    "1 when an etcd member had the NOSPACE alarm raised at its last sample in the window, otherwise 0. The database cluster cannot hold a leader lock or fail over until the alarm is disarmed."),
                                m => m.Of("noSpace")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdDatabaseBytes",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1610612736,
                                    "bytes",
                                    "The etcd database is growing towards its quota",
                                    "The largest size of an etcd member database at a sample in the window. At the quota etcd refuses writes. Check that auto-compaction is running and that the quota has been raised."),
                                m => m.Of("size")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdProposalsFailed",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "etcd proposals failed",
                                    "The number of proposals an etcd member failed to commit in the window."),
                                m => m.Of("failed")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdWalFsyncMilliseconds",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 100, "milliseconds",
                                    "etcd is slow to write to disk",
                                    "The highest average time an etcd member took to flush its log to disk at a sample in the window. Slow disk makes leader elections likely."),
                                m => m.Of("fsync") / 1000d)
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("PatroniMemberStatus", "CreatedDate", ["\"Name\""],
                        [
                            new FirstResponderMeasure("lag", FirstResponderMeasureKind.Maximum, "\"LagBytes\""),
                            new FirstResponderMeasure("restart", FirstResponderMeasureKind.Latest,
                                "\"PendingRestart\"::int"),
                            new FirstResponderMeasure("unlocked", FirstResponderMeasureKind.Latest,
                                "\"ClusterUnlocked\"::int"),
                            new FirstResponderMeasure("paused", FirstResponderMeasureKind.Latest,
                                "\"ReplayPaused\"::int")
                        ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.PatroniLagBytes",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 104857600, "bytes",
                                    "A database node is far behind",
                                    "The furthest a database node was behind the primary at a sample in the window."),
                                m => m.Of("lag")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.PatroniPendingRestart",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "A database node is waiting for a restart",
                                    "1 when a database node had a configuration change waiting for a restart at its last sample in the window, otherwise 0."),
                                m => m.Of("restart")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.PatroniClusterUnlocked",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "The database cluster has no leader lock",
                                    "1 when a database node saw the cluster without a leader lock at its last sample in the window, otherwise 0. No node is primary while this holds."),
                                m => m.Of("unlocked")),
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.PatroniReplayPaused",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "Replay is paused on a database node",
                                    "1 when replay was paused on a database node at its last sample in the window, otherwise 0."),
                                m => m.Of("paused"))
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("PatroniClusterEvent", "CreatedDate", [],
                        [
                            new FirstResponderMeasure("events", FirstResponderMeasureKind.Count)
                        ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.PatroniClusterEvents",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "The database cluster changed state",
                                    "The number of changes of role, state or timeline the database cluster recorded in the window, such as a failover."),
                                m => m.Of("events"))
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("EtcdClusterEvent", "CreatedDate", [],
                        [
                            new FirstResponderMeasure("events", FirstResponderMeasureKind.Count)
                        ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("EtcdAndPatroni.EtcdClusterEvents",
                                    FirstResponderFamily.EtcdAndPatroni,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "The etcd cluster changed state",
                                    "The number of changes of leader, health or membership the etcd cluster recorded in the window."),
                                m => m.Of("events"))
                        ])
                ]);
        }
    }
}