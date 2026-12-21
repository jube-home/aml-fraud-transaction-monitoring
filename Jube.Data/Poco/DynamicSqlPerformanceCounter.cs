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
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took. Never holds SQL text or parameter values.")]
    [PrimaryKeyConstraint("PK_DynamicSqlPerformanceCounter")]
    [TableIndex("IX_DynamicSqlPerformanceCounter_Consumer_CreatedDate", ["Consumer", "CreatedDate"])]
    [TableIndex("IX_DynamicSqlPerformanceCounter_Consumer_Trgm", ["(lower(\"Consumer\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_DynamicSqlPerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_DynamicSqlPerformanceCounter_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"],
        Method = "gin")]
    public class DynamicSqlPerformanceCounter
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Hostname of the node that wrote this row.")]
        [Key(1)]
        public string Instance { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "Stable name of the caller that ran the statements, for example AskJooby, DashboardCard, CaseForm or Other.")]
        [Key(2)]
        public string Consumer { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC timestamp this row's one minute interval was written.")]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Statements executed in this interval, whatever the outcome.")]
        [Key(4)]
        public long? Executions { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Statements that failed for any reason other than a timeout or cancellation.")]
        [Key(5)]
        public long? Failures { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Statements stopped by the statement timeout (SQLSTATE 57014) or the client command timeout.")]
        [Key(6)]
        public long? Timeouts { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Statements cancelled by the caller, for example a closed browser tab or a shutdown.")]
        [Key(7)]
        public long? Cancellations { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Statements whose result was truncated or rejected by a row cap.")]
        [Key(8)]
        public long? RowLimitHits { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Rows returned across the statements in this interval.")]
        [Key(9)]
        public long? Rows { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Total milliseconds spent executing the statements; divide by Executions for the average.")]
        [Key(10)]
        public long? TotalMilliseconds { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The slowest single statement in this interval, in milliseconds.")]
        [Key(11)]
        public long? MaximumMilliseconds { get; set; }
    }
}