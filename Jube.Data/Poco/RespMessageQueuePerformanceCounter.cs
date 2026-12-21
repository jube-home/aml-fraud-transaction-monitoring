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
        "One row per tenant, model and message queue held in RESP, per node per minute: how deep the queue was at sample time and how many messages this node put in, took off, returned and dead lettered since its last sample. A row whose figures would all be zero is not written. Depth is the whole queue, the same on every node; the other figures are this node's own.")]
    [PrimaryKeyConstraint("PK_RespMessageQueuePerformanceCounter")]
    [TableIndex("IX_RespMessageQueuePerformanceCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespMessageQueuePerformanceCounter_Tenant_CreatedDate", ["TenantRegistryId", "CreatedDate"])]
    public class RespMessageQueuePerformanceCounter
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
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Tenant that owns the queue.")]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Identity of the model of the queue; null for the tag queue, which is one per tenant.")]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.")]
        [Key(3)]
        public short? QueueId { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Messages waiting in the queue at sample time, not counting those a node holds in hand.")]
        [Key(4)]
        public long? Depth { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Messages this node put into the queue since its last sample.")]
        [Key(5)]
        public long? Enqueued { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Messages this node acknowledged, and so took off the queue, since its last sample, those it dead lettered included.")]
        [Key(6)]
        public long? Processed { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Messages this node returned to the head of the queue after a failure since its last sample.")]
        [Key(7)]
        public long? Requeued { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Messages this node wrote to the dead letter table since its last sample.")]
        [Key(8)]
        public long? DeadLettered { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Hostname of the node that wrote this row.")]
        [Key(9)]
        public string Instance { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC timestamp this row's sample was written.")]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(11)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}