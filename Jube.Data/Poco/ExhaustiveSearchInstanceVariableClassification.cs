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
        "The population statistics of one variable restricted to the classified rows, for comparison against the whole population.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceVariableClassification")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariableClassification_ExhaustiveSea",
        ["ExhaustiveSearchInstanceVariableId"], "ExhaustiveSearchInstanceVariable", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariableClassification_ImportId_Impo", ["ImportId"], "Import",
        ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariableClassification_ExhaustiveSea",
        ["ExhaustiveSearchInstanceVariableId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariableClassification_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstanceVariableClassification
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
        [ColumnType("double precision")]
        [Nullable]
        [Key(2)]
        public double? Mode { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? Mean { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? StandardDeviation { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? Kurtosis { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? Skewness { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? Maximum { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Minimum { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? Iqr { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? DistinctValues { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Bins { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(13)]
        public byte? Deleted { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceVariableId", OtherKey = "Id", CanBeNull = true)]
        [Key(14)]
        public ExhaustiveSearchInstanceVariable ExhaustiveSearchInstanceVariable { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? ImportId { get; set; }
    }
}