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
        "One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row. It is the only index the Case and Cases pages use to find the transactions carrying a value in a field (journal, lanes, drill, suppression, holds, graph): a field that is not flagged Archive Key cannot be looked up. Every live row is unique on the transaction (EntityAnalysisModelInstanceEntryGuid), ProcessingTypeId and Key, so writing a key twice corrects it and never duplicates it. ArchiveKeyReindex records whether the history of each field has been written.")]
    [PrimaryKeyConstraint("PK_ArchiveKey")]
    [ForeignKeyConstraint("FK_ArchiveKey_EntityAnalysisModelInstanceEntryGuid_Archive_Enti",
        ["EntityAnalysisModelInstanceEntryGuid"], "Archive", ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_EntryGuid", ["EntityAnalysisModelInstanceEntryGuid"],
        Include = ["Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version"])]
    [TableIndex("IX_ArchiveKey_EntryGuid_Fk", ["EntityAnalysisModelInstanceEntryGuid"],
        Comment =
            "Plain, narrow index on the Archive foreign key. The covering ArchiveKey indexes are partial on Deleted = 0, so they cannot answer the foreign key check made when an Archive row is physically deleted, nor the purge and erasure deletes, which carry no Deleted predicate.")]
    [TableIndex("IX_ArchiveKey_EntryGuid_Partial", ["EntityAnalysisModelInstanceEntryGuid"],
        Include = ["Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueLong", "Version"],
        Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Entry_Kind_Key", ["EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key"],
        Unique = true, Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Key_KeyValueBoolean", ["Key", "KeyValueBoolean"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_Key_KeyValueBoolean_Partial", ["Key", "KeyValueBoolean"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Key_KeyValueDate", ["Key", "KeyValueDate"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_Key_KeyValueDate_Partial", ["Key", "KeyValueDate"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Key_KeyValueFloat", ["Key", "KeyValueFloat"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_Key_KeyValueFloat_Partial", ["Key", "KeyValueFloat"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Key_KeyValueInteger", ["Key", "KeyValueInteger"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_Key_KeyValueInteger_Partial", ["Key", "KeyValueInteger"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_ArchiveKey_Key_KeyValueString", ["Key", "KeyValueString"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"])]
    [TableIndex("IX_ArchiveKey_Key_KeyValueString_Partial", ["Key", "KeyValueString"],
        Include = ["EntityAnalysisModelInstanceEntryGuid"], Predicate = "\"Deleted\" = 0")]
    public class ArchiveKey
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
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (ArchiveKeyProcessingType), which stage of model invocation produced the archived key, written only for elements marked Archive Key: 1 request payload field, whether extracted by XPath or reflected off an inline script; 3 inline function; 5 abstraction rule; 6 abstraction calculation; 9 HTTP adaptation; 11 activation rule; 13 TTL counter (before the upgrade that introduced Archive Key history, a TTL counter was keyed under 5 with the abstraction rules). This is NOT the same enumeration as ExhaustiveSearchInstanceVariable.ProcessingTypeId, which numbers the same concepts differently.")]
        [Key(1)]
        public byte? ProcessingTypeId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string KeyValueString { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? KeyValueInteger { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? KeyValueFloat { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? KeyValueBoolean { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? KeyValueDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? KeyValueLong { get; set; }

        [Column(Order = 9)]
        [ColumnType("uuid")]
        [NotNull]
        [Key(9)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? Version { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? EntityAnalysisModelsReprocessingRuleInstanceId { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(12)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(14)]
        public string DeletedUser { get; set; }
    }
}