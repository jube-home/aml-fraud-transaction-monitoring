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
        "One row per field flagged Archive Key, recording whether the keys of that field have been written for the whole of its history in ArchiveKey and the counts of the last walk of Archive that wrote them. Flagging a field only writes its keys for transactions processed from then on, so a walk of Archive reads the archived JSON of every earlier transaction and upserts the key. The row is the status of the field and the record of the walk in one.")]
    [PrimaryKeyConstraint("PK_ArchiveKeyReindex")]
    [TableIndex("IX_ArchiveKeyReindex_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_ArchiveKeyReindex_Model_Kind_Source", ["EntityAnalysisModelId", "SourceKindId", "SourceGuid"],
        Unique = true, Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKeyReindex_StatusId", ["StatusId"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKeyReindex_TenantRegistryId", ["TenantRegistryId"])]
    public class ArchiveKeyReindex
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the record.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the record.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant that owns the model the field belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The model the field belongs to. Field names repeat across models, so every walk is scoped to the model through Archive.")]
        [Key(3)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ArchiveKeySourceKind): 6 Request XPath, 7 Inline script property, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.")]
        [Key(4)]
        public short SourceKindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The Guid of the field the keys are for: the entity Guid, or for an inline script property the Guid derived from the inline script registration and the property name.")]
        [Key(5)]
        public Guid SourceGuid { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The ArchiveKey key: the field name, with spaces replaced by underscores exactly as the engine writes it.")]
        [Key(6)]
        public string Key { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ArchiveKeyProcessingType), the ArchiveKey.ProcessingTypeId the keys are written under: 1 Payload, 3 Inline function, 5 Abstraction rule, 6 Abstraction calculation, 9 HTTP adaptation, 11 Activation rule, 13 TTL counter.")]
        [Key(7)]
        public short ProcessingTypeId { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The typed ArchiveKey column the value is written to: 1 KeyValueString, 2 KeyValueInteger, 3 KeyValueFloat, 4 KeyValueBoolean, 5 KeyValueDate, 6 KeyValueLong.")]
        [Key(8)]
        public short ValueColumnId { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The data type of the field: 1 String, 2 Integer, 3 Float, 4 Date, 5 Boolean, 6 Latitude, 7 Longitude, 8 IP.")]
        [Key(9)]
        public short DataTypeId { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ArchiveKeyExtraction): 1 Value, the key carries the archived value; 2 Presence, the key is written as true when the path exists in the archived JSON, as for an activation rule.")]
        [Key(10)]
        public short ExtractionId { get; set; }

        [Column(Order = 12)]
        [ColumnType("text[]")]
        [NotNull]
        [ColumnComment(
            "The path of the value in Archive.Json as the segments of a Postgres text array, for example payload then the field name.")]
        [Key(11)]
        public string[] JsonPath { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ArchiveKeyReindexStatus): 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired.")]
        [Key(12)]
        public short StatusId { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ArchiveKeyReindexRequestKind): 1 Flag approved, 2 Manual, 3 Definition changed, 4 Upgrade, the walk made by the migration that introduced Archive Key history.")]
        [Key(13)]
        public short RequestKindId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the walk was requested.")]
        [Key(14)]
        public DateTime RequestedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("Who or what requested the walk.")]
        [Key(15)]
        public string RequestedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The earliest time the walk may start, so that transactions still in the archiver buffer when the field was approved are written first. Null when it may start at once.")]
        [Key(16)]
        public DateTime? EligibleDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the last walk started.")]
        [Key(17)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the last walk finished. Null until it has.")]
        [Key(18)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the walk committed a batch; a running row whose heartbeat is old was abandoned.")]
        [Key(19)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The node or process running the walk.")]
        [Key(20)]
        public string ClaimedBy { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many walks have been started for the field.")]
        [Key(21)]
        public int RunCount { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(50)")]
        [Nullable]
        [ColumnComment("The SQLSTATE of the failure that stopped the last walk, never database text. Null otherwise.")]
        [Key(22)]
        public string ErrorCode { get; set; }

        [Column(Order = 24)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The newest Archive identity the walk covers. Later transactions are keyed by the engine as they are archived.")]
        [Key(23)]
        public long HighWaterMarkId { get; set; }

        [Column(Order = 25)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The Archive identity the last committed batch finished at; an interrupted walk resumes from here.")]
        [Key(24)]
        public long LastArchiveId { get; set; }

        [Column(Order = 26)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many Archive rows of the model the last walk read.")]
        [Key(25)]
        public long Scanned { get; set; }

        [Column(Order = 27)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of those carried a value at the path.")]
        [Key(26)]
        public long WithValue { get; set; }

        [Column(Order = 28)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many ArchiveKey rows the last walk inserted.")]
        [Key(27)]
        public long Inserted { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many existing ArchiveKey rows the last walk corrected because their value differed from the archived JSON. The earlier value is kept in ArchiveKeyVersion.")]
        [Key(28)]
        public long Updated { get; set; }

        [Column(Order = 30)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many values could not be cast to the type of the field and so were counted and not keyed, as the engine would also have skipped them. WithValue less CastFailed is the number of live keys.")]
        [Key(29)]
        public long CastFailed { get; set; }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many randomly sampled Archive rows had their archived value compared with the ArchiveKey row after the walk.")]
        [Key(30)]
        public int SampleCompared { get; set; }

        [Column(Order = 32)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of the sampled rows disagreed. A mismatch is reported, not hidden.")]
        [Key(31)]
        public int SampleMismatched { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the record has been logically deleted, otherwise 0.")]
        [Key(32)]
        public short Deleted { get; set; }

        [Column(Order = 34)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the record was logically deleted.")]
        [Key(33)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the record.")]
        [Key(34)]
        public string DeletedUser { get; set; }
    }
}