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

namespace Jube.Data.Poco
{
    [Table]
    [TableComment(
        "Queued messages the database rejected for a reason that can never succeed, or that could not be read, kept with the error so an operator can replay them. Normally empty.")]
    [TableIndex("IX_RespMessageQueueDeadLetter_CreatedDate", ["CreatedDate"])]
    public class RespMessageQueueDeadLetter
    {
        [Column(Order = 1)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Identity of the dead letter, used to mark it once an operator has replayed it.")]
        public Guid? DeadLetterGuid { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Tenant that owns the queue the message was taken from.")]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Model of the queue the message was taken from.")]
        public Guid? EntityAnalysisModelGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Identity of the model of the queue the message was taken from.")]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.")]
        public short? QueueId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RespMessageQueueDeadLetterReason): 1 Integrity violation, 2 Data rejected, 3 Undeserialisable, 4 Set aside by operator, 5 Model removed, 6 Archive row not found, 7 Destination rejected, 8 Processing failed.")]
        public short? ReasonId { get; set; }

        [Column(Order = 7)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Transaction the message belongs to, null where the message could not be read.")]
        public Guid? EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Postgres error code of the rejection, null where the database was not the cause.")]
        public string SqlState { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Error text of the rejection, for operators with database access only.")]
        public string Error { get; set; }

        [Column(Order = 10)]
        [ColumnType("bytea")]
        [Nullable]
        [ColumnComment("The message exactly as queued, in MessagePack, kept so it can be replayed.")]
        public byte[] Body { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the message was set aside, in UTC.")]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When a replay command dealt with this message, in UTC. Null while it is waiting; a row with a value is no longer replayed and is removed by the retention purge.")]
        public DateTime? ReplayedDate { get; set; }
    }
}