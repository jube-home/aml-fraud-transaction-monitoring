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
        "One row for each run of the RAG corpus sync job, which compares the corpus directory shipped with the application against AskJoobyRagChunk when a node with EnableRagCorpusSync switched on starts. A run that finds the directory digest already applied writes no row. A run that has work to do writes a row as it starts, updates its counters as it goes and finishes it as Applied or Failed, so the table is both the history of every sync and the record of which corpus the database holds: the corpus held is the latest Applied row. It has no connection to any tenant.")]
    [PrimaryKeyConstraint("PK_RagHash")]
    [TableIndex("IX_RagHash_Guid", ["Guid"], Unique = true)]
    public class RagHash
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the run.")]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the run.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The name of the machine that ran the sync, as the operating system reports it.")]
        [Key(2)]
        public string HostName { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "The digest of the corpus directory the run applied or tried to apply, as 64 lower case hexadecimal characters. It is the SHA-256 of every corpus file in the directory taken in path order, each preceded by its path and length. A corpus file holds every chunk of one source file with its parent, lines, route, routing domain, source hash, text and vector, so the digest changes when a source changes, a chunk is added, removed or moved, or a chunk is newly embedded.")]
        [Key(3)]
        public string Sha256 { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (RagCorpusSyncStatus): 1 Running, 2 Applied, the corpus with this digest is now what AskJoobyRagChunk holds, 3 Failed.")]
        [Key(4)]
        public short StatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RagCorpusSyncFailure), null unless the run failed or was cancelled: 1 Corpus missing, 2 A corpus file could not be read or does not match its path, 3 A corpus file went missing while the run read it, 4 A chunk in a corpus file is invalid or does not match its hash, 6 A chunk is in two corpus files, 7 The corpus is implausibly small against the table, 8 A different corpus was applied after this one so this node holds an older corpus, 9 The database refused a statement, 10 The run was cancelled or abandoned. Never database error text.")]
        [Key(5)]
        public short? FailureId { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the run started.")]
        [Key(6)]
        public DateTime StartedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the run last wrote its progress counters.")]
        [Key(7)]
        public DateTime UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. When the run finished as Applied or Failed. Null while it is running or if it was abandoned.")]
        [Key(8)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many corpus files the corpus holds, one for each source file, which is how many the run has to read.")]
        [Key(9)]
        public int FileCount { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of those corpus files the run has read so far.")]
        [Key(10)]
        public int FilesRead { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many chunks the corpus holds in all its corpus files.")]
        [Key(11)]
        public int ChunkCount { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many chunks of the corpus are match targets that do not have a vector yet, which search finds by text only until a later corpus carries their vectors.")]
        [Key(12)]
        public int PendingCount { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many chunks the run found that AskJoobyRagChunk lacked, held only as logically deleted, or held without the vector the corpus now has, and so has to insert or revive.")]
        [Key(13)]
        public int InsertPlannedCount { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many chunks the run found that the table holds with a different parent, source file, lines, route, routing domain or source hash, and so has to update.")]
        [Key(14)]
        public int UpdatePlannedCount { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many live chunks of the table are in no corpus file, and so have to be logically deleted.")]
        [Key(15)]
        public int RemovePlannedCount { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many chunks the run has inserted, revived or given the vector the corpus now has so far.")]
        [Key(16)]
        public int InsertedCount { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many chunks the run has given new metadata so far.")]
        [Key(17)]
        public int UpdatedCount { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many chunks the run has logically deleted so far, clearing their vectors.")]
        [Key(18)]
        public int RemovedCount { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many chunks of the corpus the table already held exactly, which the run did not write.")]
        [Key(19)]
        public int UnchangedCount { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so a run is never removed physically by the application.")]
        [Key(20)]
        public byte Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the row was logically deleted.")]
        [Key(21)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user or process that logically deleted the row.")]
        [Key(22)]
        public string DeletedUser { get; set; }
    }
}