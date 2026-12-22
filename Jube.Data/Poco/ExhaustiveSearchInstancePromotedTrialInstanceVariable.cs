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
        "The population statistics of one variable as the promoted model holds them, which is what its values are normalised against at recall.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstancePromotedTrialInstanceVariable")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstancePromotedTrialInstanceVariable_Import", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_Truncated_ESITIVP_ESITIV", ["ExhaustiveSearchInstanceTrialInstanceVariableId"],
        "ExhaustiveSearchInstanceTrialInstanceVariable", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstanceVariab_980898db", ["ImportId"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstanceVariable_Exhaus",
        ["ExhaustiveSearchInstanceTrialInstanceVariableId"])]
    public class ExhaustiveSearchInstancePromotedTrialInstanceVariable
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
        public int? ExhaustiveSearchInstanceTrialInstanceVariableId { get; set; }

        [Column(Order = 3)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(2)]
        public double? Mean { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? StandardDeviation { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? Kurtosis { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? Skewness { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? Maximum { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? Minimum { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Iqr { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(11)]
        public bool? Positive { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceTrialInstanceVariableId", OtherKey = "Id", CanBeNull = true)]
        [Key(19)]
        public ExhaustiveSearchInstanceTrialInstanceVariable ExhaustiveSearchInstanceTrialInstanceVariable { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstancePromotedTrialInstanceVariableId",
            CanBeNull = true)]
        [Key(21)]
        public IEnumerable<ExhaustiveSearchInstancePrescriptionHistogram>
            ExhaustiveSearchInstancePrescriptionHistogram { get; set; }
    }
}