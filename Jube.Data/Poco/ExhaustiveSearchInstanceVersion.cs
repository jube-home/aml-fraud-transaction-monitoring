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
        "Audit history for ExhaustiveSearchInstance. On update the superseded ExhaustiveSearchInstance row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. ExhaustiveSearchInstanceId points back at the live row. See ExhaustiveSearchInstance for what the columns mean.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceVersion")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId_Entity", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId_E",
        ["ExhaustiveSearchInstanceId"], "ExhaustiveSearchInstance", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId", ["EntityAnalysisModelId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId", ["ExhaustiveSearchInstanceId"])]
    public class ExhaustiveSearchInstanceVersion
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
        public int ExhaustiveSearchInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(6)]
        public byte? ReportTable { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(7)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ModelsSinceBest { get; set; }

        [Column(Order = 10)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(9)]
        public Guid Guid { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string Name { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How far the training run has got, counting up through the pipeline. 0=Awaiting Server, 1=Query for base case data, 2=Calculating statistics for base case, 3=Normalising data for unsupervised learning, 4=Unsupervised training, 5=Unsupervised training recall, 6=Unsupervised training statistics creation, 7=Query for class filter data, 8=Statistics for class filter data, 9=Shuffling data, 10=Normalising data, 11=Over sampling or symmetric sampling, 12=Storing final data, 13=Correlation analysis, 14=Multicollinearity analysis, 15=Supervised learning, 16=Finished, 17=Finished no class available, 18=Stopping, 19=Stopped, 20=No data found for the configured data source. 16, 17, 19, 20 and anything above 20 are terminal; a run is only picked up by a server while it is still 0. Performance charts are only meaningful from 14 onwards.")]
        [Key(11)]
        public byte? StatusId { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? Models { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public double? Score { get; set; }

        [Column(Order = 21)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(14)]
        public int? TopologyComplexity { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(17)]
        public byte[] Object { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(18)]
        public byte? Deleted { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string DeletedUser { get; set; }

        [Column(Order = 27)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(20)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 28)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string CreatedUser { get; set; }

        [Column(Order = 29)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? Version { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? InheritedId { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(24)]
        public byte? Anomaly { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(25)]
        public double AnomalyProbability { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(26)]
        public byte? Filter { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(27)]
        public string FilterSql { get; set; }

        [Column(Order = 15)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(28)]
        public string FilterJson { get; set; }

        [Column(Order = 17)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(29)]
        public string FilterTokens { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(30)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [Nullable]
        [Key(31)]
        public int? AnomalyAlgorithmId { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [Key(32)]
        public string AnomalyParametersJson { get; set; }

        [Column(Order = 33)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Exhaustive Search Instance carried at the moment this superseded version was copied out of the live row in ExhaustiveSearchInstance.")]
        [Key(33)]
        public string Description { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [Key(34)]
        public string AnomalyReportJson { get; set; }

        [Column(Order = 35)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(35)]
        public double? BaseRate { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(36)]
        public byte? Bootstrap { get; set; }

        [Column(Order = 37)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(37)]
        public string BootstrapMethod { get; set; }

        [Column(Order = 38)]
        [ColumnType("integer")]
        [Nullable]
        [Key(38)]
        public int? BootstrapRowsAdded { get; set; }

        [Column(Order = 39)]
        [ColumnType("integer")]
        [Nullable]
        [Key(39)]
        public int? BootstrapTo { get; set; }

        [Column(Order = 40)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(40)]
        public double? BootstrapWeightFactor { get; set; }

        [Column(Order = 41)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(41)]
        public ExhaustiveCalibrationMethod? CalibrationMethodId { get; set; }

        [Column(Order = 42)]
        [ColumnType("text")]
        [Nullable]
        [Key(42)]
        public string CategoricalOptionsJson { get; set; }

        [Column(Order = 43)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(43)]
        public double? ChallengerModelBaseProbability { get; set; }

        [Column(Order = 44)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(44)]
        public byte? DataSourceId { get; set; }

        [Column(Order = 45)]
        [ColumnType("integer")]
        [Nullable]
        [Key(45)]
        public int? ExhaustiveInstanceCsvId { get; set; }

        [Column(Order = 46)]
        [ColumnType("integer")]
        [Nullable]
        [Key(46)]
        public int? ExhaustiveInstanceJsonId { get; set; }

        [Column(Order = 47)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The monitoring threshold of this version.")]
        [Key(47)]
        public double? MonitoringThreshold { get; set; }
    }
}