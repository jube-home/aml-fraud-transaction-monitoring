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
        "A categorical payload field one hot encoded for an Exhaustive model, with the vocabulary of levels it was fitted against. Each resulting indicator becomes its own ExhaustiveSearchInstanceVariable.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceCategoricalField")]
    [ForeignKeyConstraint("FK_ESICategoricalField_Instance", ["ExhaustiveSearchInstanceId"], "ExhaustiveSearchInstance",
        ["Id"])]
    [TableIndex("IX_ESICategoricalField_InstanceId", ["ExhaustiveSearchInstanceId"])]
    public class ExhaustiveSearchInstanceCategoricalField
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
        [Key(1)]
        public int? ExhaustiveSearchInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(512)")]
        [Nullable]
        [Key(2)]
        public string SourceName { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which part of the invocation payload the value is read from at recall, and the prefix the variable is named with. 1=Payload, 2=Dictionary, 3=TtlCounter, 4=Sanction, 5=Abstraction, 6=AbstractionCalculation. Anything else, NULL included, is read as Abstraction. Categorical fields are always 1, since only payload fields are one hot encoded. This is NOT the same enumeration as ArchiveKey.ProcessingTypeId, which numbers the same concepts differently.")]
        [Key(3)]
        public byte? ProcessingTypeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string VocabularyJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(6)]
        public byte? Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ImportId { get; set; }
    }
}