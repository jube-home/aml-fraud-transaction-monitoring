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
        "Superseded ArchiveKey rows, kept when an entry is replaced, for instance by reprocessing. The live projection is in ArchiveKey.")]
    [PrimaryKeyConstraint("PK_ArchiveKeyVersion")]
    [ForeignKeyConstraint("FK_ArchiveKeyVersion_ArchiveKeyId_ArchiveKey_Id", ["ArchiveKeyId"], "ArchiveKey", ["Id"])]
    [TableIndex("IX_ArchiveKeyVersion_ArchiveKeyId", ["ArchiveKeyId"])]
    [TableIndex("IX_ArchiveKeyVersion_EntityAnalysisModelInstanceEntryGuid_Key_P",
        ["EntityAnalysisModelInstanceEntryGuid", "Key", "ProcessingTypeId"])]
    public class ArchiveKeyVersion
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
        [ColumnType("bigint")]
        [Nullable]
        [Key(1)]
        public long ArchiveKeyId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which stage of model invocation produced the archived key, written only for elements marked for the report table. 1=request payload field, whether extracted by XPath or reflected off an inline script; 3=inline function; 5=abstraction rule, and also a TTL counter defaulted to zero; 6=abstraction calculation; 9=HTTP adaptation; 11=activation rule. This is NOT the same enumeration as ExhaustiveSearchInstanceVariable.ProcessingTypeId, which numbers the same concepts differently.")]
        [Key(2)]
        public byte? ProcessingTypeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string KeyValueString { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? KeyValueInteger { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? KeyValueFloat { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public byte? KeyValueBoolean { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? KeyValueDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? KeyValueLong { get; set; }

        [Column(Order = 11)]
        [ColumnType("uuid")]
        [NotNull]
        [Key(10)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? EntityAnalysisModelsReprocessingRuleInstanceId { get; set; }
    }
}