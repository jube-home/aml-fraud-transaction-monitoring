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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The variables one candidate topology was given, in sequence, with Removed marking those the search dropped.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceTrialInstanceVariable")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId_Impor", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_Truncated_ESITIV_ESITI", ["ExhaustiveSearchInstanceTrialInstanceId"],
        "ExhaustiveSearchInstanceTrialInstance", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceVariable_Exhau_6ded074a",
        ["ExhaustiveSearchInstanceTrialInstanceId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceVariable_ExhaustiveSear",
        ["ExhaustiveSearchInstanceVariableId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceVariable_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstanceTrialInstanceVariable
    {
        [Column("Id", Order = 1)]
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
        public int? ExhaustiveSearchInstanceVariableId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(2)]
        public int? Removed { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ExhaustiveSearchInstanceTrialInstanceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? VariableSequence { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceTrialInstanceVariableId", CanBeNull = true)]
        [Key(5)]
        public IEnumerable<ExhaustiveSearchInstancePromotedTrialInstanceVariable>
            ExhaustiveSearchInstancePromotedTrialInstanceVariable { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceTrialInstanceVariableId", CanBeNull = true)]
        [Key(6)]
        public IEnumerable<ExhaustiveSearchInstancePromotedTrialInstanceSensitivity>
            ExhaustiveSearchInstancePromotedTrialInstanceSensitivity { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(8)]
        public byte? Deleted { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceTrialInstanceId", OtherKey = "Id", CanBeNull = true)]
        [Key(9)]
        public ExhaustiveSearchInstanceTrialInstance ExhaustiveSearchInstanceTrialInstance { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? ImportId { get; set; }
    }
}