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
        "The default way to hand transactions to the engine without waiting for the answer: a durable queue in the same database, so no extra infrastructure is needed. A producer inserts a row (through the API or directly); an engine node claims a batch with FOR UPDATE SKIP LOCKED, runs each payload through the model, and deletes the row on success. A node that dies mid-batch simply stops renewing the claim and the rows become available again, so delivery is at least once.")]
    [PrimaryKeyConstraint("PK_TransactionInboundQueue")]
    [TableIndex("IX_TransactionInboundQueue_Claim", ["StatusId", "AvailableDate", "Id"])]
    public class TransactionInboundQueue
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The model that should process the payload. Joins EntityAnalysisModel on Guid.")]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("bytea")]
        [NotNull]
        [ColumnComment("The transaction exactly as the producer sent it, normally JSON bytes.")]
        [Key(2)]
        public byte[] Payload { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (TransactionInboundQueueStatus): 1 Pending, 2 Processing (claimed by a node), 3 Dead (gave up; kept for an operator to requeue or delete), 4 Completed and 5 Deleted (logical removals with the payload emptied; the retention purge removes them physically under the purge role).")]
        [Key(3)]
        public short StatusId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many times a node has claimed the row.")]
        [Key(4)]
        public int Attempts { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. Not claimed before this instant; pushed forward with a growing delay after each failure.")]
        [Key(5)]
        public DateTime AvailableDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. While a node holds the row, until when; after this another node may take it.")]
        [Key(6)]
        public DateTime? LockedUntil { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The node that claimed the row.")]
        [Key(7)]
        public string LockedBy { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("A short plain reason for the last failure or for dead-lettering; never database text.")]
        [Key(8)]
        public string LastError { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user whose API key enqueued the row.")]
        [Key(9)]
        public string EnqueuedBy { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the row was enqueued.")]
        [Key(10)]
        public DateTime CreatedDate { get; set; }
    }
}