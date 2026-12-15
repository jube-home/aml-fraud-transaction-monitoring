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
using Jube.Data.Repository.Models;
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The trial that was promoted to be the live Exhaustive model, with its confusion matrix, its score, the serialised network and everything about how its probabilities were calibrated and why.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstancePromotedTrialInstance")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstancePromotedTrialInstance_ImportId_Impor", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_Truncated_ESIPTI_ESITI", ["ExhaustiveSearchInstanceTrialInstanceId"],
        "ExhaustiveSearchInstanceTrialInstance", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstance_ExhaustiveSear",
        ["ExhaustiveSearchInstanceTrialInstanceId"])]
    [TableIndex("IX_ExhaustiveSearchInstancePromotedTrialInstance_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstancePromotedTrialInstance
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
        [ColumnType("double precision")]
        [Nullable]
        [Key(1)]
        public double? Score { get; set; }

        [Column(Order = 3)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(2)]
        public int? TopologyComplexity { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? TruePositive { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? TrueNegative { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? FalsePositive { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? FalseNegative { get; set; }

        [Column(Order = 12)]
        [ColumnType("jsonb")]
        [NotNull]
        [DataType(DataType.BinaryJson)]
        [Key(7)]
        public string Json { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ExhaustiveSearchInstanceTrialInstanceId { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(10)]
        public byte? Active { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceTrialInstanceId",
            OtherKey = "Id", CanBeNull = true)]
        [Key(11)]
        public ExhaustiveSearchInstanceTrialInstance ExhaustiveSearchInstanceTrialInstance { get; set; }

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

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? ImportId { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(15)]
        public ExhaustiveCalibrationMethod? CalibrationMethodId { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public ExhaustiveCalibrationInput? CalibrationInputId { get; set; }

        [Column(Order = 18)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(17)]
        public double? CalibrationSlope { get; set; }

        [Column(Order = 19)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(18)]
        public double? CalibrationIntercept { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(19)]
        public double? CalibrationEpsilon { get; set; }

        [Column(Order = 21)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(20)]
        public double? TrainingPrior { get; set; }

        [Column(Order = 22)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(21)]
        public double? CalibrationPrior { get; set; }

        [Column(Order = 23)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(22)]
        public double? BaseRate { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public ExhaustiveBaseRateSource? BaseRateSourceId { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? CalibrationSampleSize { get; set; }

        [Column(Order = 26)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(25)]
        public ExhaustiveCalibrationStatus? CalibrationStatusId { get; set; }

        [Column(Order = 27)]
        [ColumnType("text")]
        [Nullable]
        [Key(26)]
        public string CalibrationReason { get; set; }

        [Column(Order = 28)]
        [ColumnType("text")]
        [Nullable]
        [Key(27)]
        public string CalibrationQualityJson { get; set; }

        [Column(Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [Key(28)]
        public string CalibrationParametersJson { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(29)]
        public AdvancedAnalyticsModelKind? KindId { get; set; }

        [Column(Order = 31)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(30)]
        public string MetricsJson { get; set; }

        [Column(Order = 32)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(31)]
        public string VariablesJson { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 8)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(32)]
        public byte[] Object { get; set; }
    }
}