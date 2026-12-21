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
        "The correlation between one pair of Exhaustive variables, which is what the multicollinearity stage uses to drop redundant inputs.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceVariableMultiCollinearity")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariableMultiCollinearity_Exhaustive",
        ["ExhaustiveSearchInstanceVariableId"], "ExhaustiveSearchInstanceVariable", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId_I", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariableMultiCollinearity_TestExhaus",
        ["TestExhaustiveSearchInstanceVariableId"], "ExhaustiveSearchInstanceVariable", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariableMultiCollinearity_Exhaustive",
        ["ExhaustiveSearchInstanceVariableId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariableMultiCollinearity_ImportId", ["ImportId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariableMultiCollinearity_T_741a1103",
        ["TestExhaustiveSearchInstanceVariableId"])]
    public class ExhaustiveSearchInstanceVariableMultiCollinearity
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
        public int? ExhaustiveSearchInstanceVariableId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TestExhaustiveSearchInstanceVariableId { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? Correlation { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? CorrelationAbsRank { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(6)]
        public byte? Deleted { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceVariableId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(7)]
        public ExhaustiveSearchInstanceVariable ExhaustiveSearchInstanceVariable { get; set; }

        [Association(ThisKey = "TestExhaustiveSearchInstanceVariableId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(8)]
        public ExhaustiveSearchInstanceVariable TestExhaustiveSearchInstanceVariable { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? ImportId { get; set; }
    }
}