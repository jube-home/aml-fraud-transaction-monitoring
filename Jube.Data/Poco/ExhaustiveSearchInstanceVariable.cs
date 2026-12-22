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
        "One input variable of an Exhaustive model, with the population statistics, correlation and binning calculated for it during training, how it is normalised, and, where it is a one hot indicator, which categorical field and level it stands for.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceVariable")]
    [ForeignKeyConstraint("FK_ESIVariable_CategoricalField", ["CategoricalFieldId"],
        "ExhaustiveSearchInstanceCategoricalField", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId_",
        ["ExhaustiveSearchInstanceId"], "ExhaustiveSearchInstance", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVariable_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariable_CategoricalFieldId", ["CategoricalFieldId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceId", ["ExhaustiveSearchInstanceId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVariable_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstanceVariable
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
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which part of the invocation payload the value is read from at recall, and the prefix the variable is named with. 1=Payload, 2=Dictionary, 3=TtlCounter, 4=Sanction, 5=Abstraction, 6=AbstractionCalculation. Anything else, NULL included, is read as Abstraction. Categorical fields are always 1, since only payload fields are one hot encoded. This is NOT the same enumeration as ArchiveKey.ProcessingTypeId, which numbers the same concepts differently.")]
        [Key(3)]
        public byte? ProcessingTypeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? Mode { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? Mean { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? StandardDeviation { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? Kurtosis { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Skewness { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? Maximum { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(10)]
        public double? Minimum { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(11)]
        public double? Iqr { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(12)]
        public byte? PrescriptionSimulation { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How the variable is scaled before it reaches the network, decided automatically from the population statistics rather than configured. 0=none, the variable is constant because its maximum is zero; 1=binary, already bounded between zero and one; 2=Z score standardisation against Mean and StandardDeviation. Only 2 transforms the value at recall.")]
        [Key(13)]
        public byte? NormalisationTypeId { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? DistinctValues { get; set; }

        [Column(Order = 16)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(15)]
        public double? Correlation { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? CorrelationAbsRank { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? Bins { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? VariableSequence { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceId", OtherKey = "Id", CanBeNull = true)]
        [Key(19)]
        public ExhaustiveSearchInstance ExhaustiveSearchInstance { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceVariableId", CanBeNull = true)]
        [Key(20)]
        public IEnumerable<ExhaustiveSearchInstanceVariableAnomaly> ExhaustiveSearchInstanceVariableAnomaly
        {
            get;
            set;
        }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceVariableId", CanBeNull = true)]
        [Key(21)]
        public IEnumerable<ExhaustiveSearchInstanceVariableClassification>
            ExhaustiveSearchInstanceVariableClassification { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceVariableId", CanBeNull = true)]
        [Key(22)]
        public IEnumerable<ExhaustiveSearchInstanceVariableHistogram> ExhaustiveSearchInstanceVariableHistogram
        {
            get;
            set;
        }

        [Key(23)]
        public IEnumerable<ExhaustiveSearchInstanceVariableHistogramClassification>
            ExhaustiveSearchInstanceVariableHistogramClassification { get; set; }

        [Key(24)]
        public IEnumerable<ExhaustiveSearchInstanceVariableHistogramAnomaly>
            ExhaustiveSearchInstanceVariableHistogramAnomaly { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceVariableId", CanBeNull = true)]
        [Key(25)]
        public IEnumerable<ExhaustiveSearchInstanceVariableMultiCollinearity>
            ExhaustiveSearchInstanceVariableMultiCollinearity { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(26)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(27)]
        public byte? Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(28)]
        public int? ImportId { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(29)]
        public int? CategoricalFieldId { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which indicator of a one hot encoded categorical field this variable is. 1=Level, a named level held in CategoricalLevel; 2=Other, the catch all for levels outside the vocabulary; 3=Missing, the indicator for an absent value. NULL when the variable is not categorical, in which case CategoricalFieldId, CategoricalLevel and CategoricalIndicatorIndex are NULL too.")]
        [Key(30)]
        public byte? CategoricalKind { get; set; }

        [Column(Order = 25)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [Key(31)]
        public string CategoricalLevel { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(32)]
        public int? CategoricalIndicatorIndex { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceVariableId", CanBeNull = true)]
        [Key(33)]
        public IEnumerable<ExhaustiveSearchInstanceVariableHistogramClass>
            ExhaustiveSearchInstanceVariableHistogramClass { get; set; }
    }
}