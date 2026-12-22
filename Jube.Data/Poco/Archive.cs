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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The permanent record of model invocations: one row per transaction processed, holding the whole request and response payload as JSON along with the entry key value, the elevation reached, the activation count and the reference date. This is the table that grows fastest in the system and the one most analysis is built on, so never read it without a date range or a key. ArchiveKey holds the same entry broken out into searchable columns.")]
    [PrimaryKeyConstraint("PK_Archive")]
    [ForeignKeyConstraint("FK_Archive_EntityAnalysisModelId_EntityAnalysisModel_Id", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_Archive_CreatedDate", ["CreatedDate DESC"])]
    [TableIndex("IX_Archive_EntityAnalysisModelId_EntityAnalysisModelActivationR",
        ["EntityAnalysisModelId", "EntityAnalysisModelActivationRuleId", "ActivationRuleCount"])]
    [TableIndex("IX_Archive_EntityAnalysisModelId_EntryKeyValue", ["EntityAnalysisModelId", "EntryKeyValue"])]
    [TableIndex("IX_Archive_EntityAnalysisModelId_ReferenceDate", ["EntityAnalysisModelId", "ReferenceDate DESC"])]
    [TableIndex("IX_Archive_EntityAnalysisModelInstanceEntryGuid", ["EntityAnalysisModelInstanceEntryGuid"],
        Unique = true)]
    [TableIndex("IX_Archive_EntryKeyValue_EntityAnalysisModelId", ["EntryKeyValue", "EntityAnalysisModelId DESC"])]
    [TableIndex("IX_Archive_Json", ["Json"], Method = "gin")]
    [TableIndex("IX_Archive_Model_ReferenceDate_Hold", ["EntityAnalysisModelId", "ReferenceDate", "Id"],
        Predicate = "\"Json\" ? 'hold'",
        Comment =
            "Holds only: serves the held payments list of a model, oldest transaction first, without reading the transactions that were never held.")]
    [TableIndex("IX_Archive_ReferenceDate", ["ReferenceDate DESC"])]
    public class Archive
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
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(1)]
        public string Json { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string EntryKeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? ResponseElevation { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? EntityAnalysisModelActivationRuleId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ActivationRuleCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the platform first processed the transaction, in UTC. Reprocessing does not change it; see LastRewrittenDate for when a record was last rewritten.")]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? ReferenceDate { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = false)]
        [Key(10)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Version { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? EntityAnalysisModelsReprocessingRuleInstanceId { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When reprocessing last rewrote this record, in UTC. Null for a record that reprocessing has never rewritten, and for a record a replay found already equal to its replay and so left alone. CreatedDate is never moved by a replay and keeps the time the platform first processed the transaction; this column is the only mark of a rewrite, alongside Version and EntityAnalysisModelsReprocessingRuleInstanceId.")]
        [Key(13)]
        public DateTime? LastRewrittenDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline. What the response elevation range of the transaction did at the time it was processed, stamped once from the same resolution that raises the payment hold: 1 when the range holds, so the payment waited for a person to release or refuse it, 2 when the range declines, and 0 when the elevation fell in no range, in a range that neither holds nor declines, or when an Inline Script vetoed the hold. The outcomes are exclusive, a transaction being exactly one of them, and a range that carries both flags resolves to 2, Decline. It never changes when the hold is later released or refused, nor when reprocessing rewrites the record. The payload carries the same id as responseElevationOutcomeId.")]
        [Key(14)]
        public short ResponseElevationOutcomeId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the row was written by a bulk insert, UTC; CreatedDate is when the transaction was queued")]
        [Key(15)]
        public DateTime? BatchedDate { get; set; }
    }
}