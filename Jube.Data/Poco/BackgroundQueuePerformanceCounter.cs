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
        "One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped. Read Depth against MaximumDepth and Dropped first: a queue that is deep, or that is dropping, is losing or delaying work. Queue names are stable, for example CaseNarrativeRefreshQueue, WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Pending, ProcessOutbox:Dead, AMQP:jubeProcesses and ConnectionPool:Busy.")]
    [PrimaryKeyConstraint("PK_BackgroundQueuePerformanceCounter")]
    [TableIndex("IX_BackgroundQueuePerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_BackgroundQueuePerformanceCounter_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_BackgroundQueuePerformanceCounter_Queue_CreatedDate", ["Queue", "CreatedDate"])]
    [TableIndex("IX_BackgroundQueuePerformanceCounter_Queue_Trgm", ["(lower(\"Queue\")) gin_trgm_ops"], Method = "gin")]
    public class BackgroundQueuePerformanceCounter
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC timestamp this row's one minute sample was written.")]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "Stable name of the queue, buffer, backlog or gauge, for example ProcessOutbox:Dead, AMQP:jubeWebhooks, AMQP:jubeWebhooks:Consumers or ConnectionPool:Busy.")]
        [Key(3)]
        public string Queue { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Items waiting at sample time (rows for the ProcessOutbox queues, messages for the AMQP queues). For the :Consumers and ConnectionPool gauges it is the gauge value itself.")]
        [Key(4)]
        public long? Depth { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The highest depth seen in the minute where the queue tracks it cheaply; otherwise equal to Depth.")]
        [Key(5)]
        public long? MaximumDepth { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Items added in the minute, where the queue already counts them; otherwise 0.")]
        [Key(6)]
        public long? Enqueued { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Items taken out in the minute, where the queue already counts them; otherwise 0.")]
        [Key(7)]
        public long? Dequeued { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Items refused or discarded in the minute because the queue was full, where the queue already counts them; otherwise 0.")]
        [Key(8)]
        public long? Dropped { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Age of the oldest waiting item at sample time, in milliseconds, where known; null where the queue cannot say.")]
        [Key(9)]
        public long? OldestMilliseconds { get; set; }
    }
}