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
        "One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent. Read Alive and RunningMilliseconds first: Alive 0 means the loop or service has ended or faulted, and a large RunningMilliseconds means the cycle in flight has been running that long.")]
    [PrimaryKeyConstraint("PK_BackgroundJobPerformanceCounter")]
    [TableIndex("IX_BackgroundJobPerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_BackgroundJobPerformanceCounter_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_BackgroundJobPerformanceCounter_Job_CreatedDate", ["Job", "CreatedDate"])]
    [TableIndex("IX_BackgroundJobPerformanceCounter_Job_Trgm", ["(lower(\"Job\")) gin_trgm_ops"], Method = "gin")]
    public class BackgroundJobPerformanceCounter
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
            "Stable name of the background job, for example CachePruneTask, GraphJobs:Build or Purge:OpenTelemetryMetric.")]
        [Key(2)]
        public string Job { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC timestamp this row's one minute sample was written.")]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "1 while the job's loop or service is running, 0 once it has ended or faulted. A 0 on a job that should run forever is a dead job; see LastError.")]
        [Key(4)]
        public int? Alive { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many loops or tasks sharing this job name are still running at sample time.")]
        [Key(5)]
        public int? Workers { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Cycles or items completed in this minute, successful or not.")]
        [Key(6)]
        public long? Runs { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Runs in this minute that failed.")]
        [Key(7)]
        public long? Failures { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Runs in this minute that had nothing to do or deferred their work.")]
        [Key(8)]
        public long? Skipped { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Things processed in this minute, for example rows purged, events drained or messages relayed.")]
        [Key(9)]
        public long? Items { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Total milliseconds spent in runs that completed in this minute; divide by Runs for the average.")]
        [Key(10)]
        public long? TotalMilliseconds { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The slowest single run that completed in this minute, in milliseconds.")]
        [Key(11)]
        public long? MaximumMilliseconds { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "How long the oldest run still in flight has been running at sample time, in milliseconds; 0 when none is in flight. This is the stuck detector.")]
        [Key(12)]
        public long? RunningMilliseconds { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many runs in a row have failed up to sample time; resets on the next success.")]
        [Key(13)]
        public int? ConsecutiveFailures { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC time the most recent run started, if any since the node started.")]
        [Key(14)]
        public DateTime? LastStartedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC time the most recent run finished, if any since the node started.")]
        [Key(15)]
        public DateTime? LastCompletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC time of the most recent failure or unexpected end, if any since the node started.")]
        [Key(16)]
        public DateTime? LastFailedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Category of the most recent failure followed by a reference to the application log line that carries the full exception, for example DatabaseTimeout (ref 1a2b3c4d). Never the exception text.")]
        [Key(17)]
        public string LastError { get; set; }
    }
}