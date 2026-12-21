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
        "Superseded Archive rows, kept when an archived entry is rewritten, for instance by reprocessing. The live entry is in Archive.")]
    [PrimaryKeyConstraint("PK_ArchiveVersion")]
    [ForeignKeyConstraint("FK_ArchiveVersion_ArchiveId_Archive_Id", ["ArchiveId"], "Archive", ["Id"])]
    [ForeignKeyConstraint("FK_ArchiveVersion_EntityAnalysisModelId_EntityAnalysisModel_Id", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_ArchiveVersion_ArchiveId", ["ArchiveId"])]
    [TableIndex("IX_ArchiveVersion_EntityAnalysisModelId", ["EntityAnalysisModelId"])]
    public class ArchiveVersion
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(1)]
        public string Json { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 2)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long ArchiveId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string EntryKeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? ResponseElevation { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? EntityAnalysisModelActivationRuleId { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ActivationRuleCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? ReferenceDate { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = false)]
        [Key(11)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? EntityAnalysisModelsReprocessingRuleInstanceId { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When reprocessing last rewrote the superseded record before it was superseded, in UTC, copied from Archive.LastRewrittenDate at the moment the record was versioned. Null when the superseded record had never been rewritten.")]
        [Key(14)]
        public DateTime? LastRewrittenDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Enumeration (ResponseElevationOutcome): 0 None, 1 Hold, 2 Decline, copied from Archive.ResponseElevationOutcomeId at the moment the record was versioned. The outcomes are exclusive, a transaction being exactly one of them.")]
        [Key(15)]
        public short ResponseElevationOutcomeId { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the superseded record was written by a bulk insert, in UTC, copied from Archive.BatchedDate at the moment the record was versioned. Null for a record written before the column existed.")]
        [Key(16)]
        public DateTime? BatchedDate { get; set; }
    }
}