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
    public static class PostgresChecks
    {
        public const string Source = "Postgres";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Postgres, "Postgres metrics", true,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("PostgresMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("waiting", FirstResponderMeasureKind.Maximum, "\"WaitingBackends\""),
                        new FirstResponderMeasure("longest", FirstResponderMeasureKind.Maximum,
                            "\"LongestRunningQuerySeconds\""),
                        new FirstResponderMeasure("deadlocks", FirstResponderMeasureKind.Increase, "\"Deadlocks\""),
                        new FirstResponderMeasure("lag", FirstResponderMeasureKind.Maximum,
                            "\"ReplicationLagSeconds\""),
                        new FirstResponderMeasure("hit", FirstResponderMeasureKind.Minimum, "\"CacheHitRatioPercent\""),
                        new FirstResponderMeasure("committed", FirstResponderMeasureKind.Increase,
                            "\"TransactionsCommitted\""),
                        new FirstResponderMeasure("rolledBack", FirstResponderMeasureKind.Increase,
                            "\"TransactionsRolledBack\"")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.WaitingBackendsMaximum", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "count",
                                "Database sessions are waiting on locks",
                                "The most database sessions waiting for a lock at a sample in the window."),
                            m => m.Of("waiting")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.LongestRunningQuerySeconds",
                                FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 60, "seconds",
                                "A database query ran for a long time",
                                "The longest a query had been running at a sample in the window."),
                            m => m.Of("longest")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.Deadlocks", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The database detected deadlocks",
                                "The number of deadlocks the database detected in the window."),
                            m => m.Of("deadlocks")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.ReplicationLagSeconds", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 30, "seconds",
                                "A replica is behind the primary",
                                "The furthest a replica was behind the primary at a sample in the window."),
                            m => m.Of("lag")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.CacheHitRatioPercent", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Below, 90, "percent",
                                "The database is reading from disk",
                                "The lowest share of block reads the database served from memory at a sample in the window."),
                            m => m.Of("hit")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.RollbackShare", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "percent",
                                "Many database transactions rolled back",
                                "The share of the transactions in the window that rolled back. Evaluated only where there were at least a hundred."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("rolledBack"),
                                m.Of("committed") + m.Of("rolledBack"), 100))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("PostgresReplicationStatus", "CreatedDate", ["\"ApplicationName\""],
                    [
                        new FirstResponderMeasure("replay", FirstResponderMeasureKind.Maximum, "\"ReplayLagSeconds\"")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.ReplayLagSeconds", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 30, "seconds",
                                "A standby is slow to replay",
                                "The furthest a standby was behind in replaying what it had received, at a sample in the window."),
                            m => m.Of("replay"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("PostgresLogEntry", "CreatedDate", [],
                    [
                        new FirstResponderMeasure("errors", FirstResponderMeasureKind.CountWhere,
                            "\"Level\" IN ('ERROR', 'FATAL', 'PANIC')")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Postgres.ErrorLogLines", FirstResponderFamily.Postgres,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The database logged errors",
                                "The number of lines the database logged at error level or worse in the window."),
                            m => m.Of("errors"))
                    ])
            ]);
        }
    }
}