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
        "Archive shaped rows served by the mock endpoints for demonstration and testing. Not real traffic, and the mock endpoints are switched off in any environment being scanned or measured.")]
    [PrimaryKeyConstraint("PK_MockArchive")]
    [ForeignKeyConstraint("FK_MockArchive_EntityAnalysisModelId_EntityAnalysisModel_Id", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_MockArchive_CreatedDate", ["CreatedDate DESC"])]
    [TableIndex("IX_MockArchive_EntityAnalysisModelId_EntityAnalysisModelActivat",
        ["EntityAnalysisModelId", "EntityAnalysisModelActivationRuleId", "ActivationRuleCount"])]
    [TableIndex("IX_MockArchive_EntityAnalysisModelId_EntryKeyValue", ["EntityAnalysisModelId", "EntryKeyValue"])]
    [TableIndex("IX_MockArchive_EntityAnalysisModelId_ReferenceDate", ["EntityAnalysisModelId", "ReferenceDate DESC"])]
    [TableIndex("IX_MockArchive_EntityAnalysisModelInstanceEntryGuid", ["EntityAnalysisModelInstanceEntryGuid"],
        Unique = true)]
    [TableIndex("IX_MockArchive_EntryKeyValue_EntityAnalysisModelId", ["EntryKeyValue", "EntityAnalysisModelId DESC"])]
    [TableIndex("IX_MockArchive_Json", ["Json"], Method = "gin")]
    [TableIndex("IX_MockArchive_ReferenceDate", ["ReferenceDate DESC"])]
    public class MockArchive
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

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
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? ReferenceDate { get; set; }
    }
}