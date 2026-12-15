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
        "The receiver operating characteristic of the promoted model: the confusion matrix at each threshold.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstancePromotedTrialInstanceRoc")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId_Im", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_Truncated_ESIPTIR_ESITI", ["ExhaustiveSearchInstanceTrialInstanceId"],
        "ExhaustiveSearchInstanceTrialInstance", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ExhaustiveS",
        ["ExhaustiveSearchInstanceTrialInstanceId"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstancePromotedTrialInstanceRoc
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
        public int? TruePositive { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TrueNegative { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? FalsePositive { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? FalseNegative { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? Score { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? ExhaustiveSearchInstanceTrialInstanceId { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? Threshold { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(9)]
        public byte? Deleted { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceTrialInstanceId", OtherKey = "Id", CanBeNull = true)]
        [Key(11)]
        public ExhaustiveSearchInstanceTrialInstance ExhaustiveSearchInstanceTrialInstance { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? ImportId { get; set; }
    }
}