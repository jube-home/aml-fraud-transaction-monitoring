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
        "One Exhaustive model: a neural network searched for automatically over the model's own data, carrying where its training data comes from, the filter and anomaly settings it was given, how far training has got and the score of the best topology found. The fitted network is in ExhaustiveSearchInstancePromotedTrialInstance.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstance")]
    [ForeignKeyConstraint("FK_ESI_InstanceCsv", ["ExhaustiveInstanceCsvId"], "ExhaustiveInstanceCsv", ["Id"])]
    [ForeignKeyConstraint("FK_ESI_InstanceJson", ["ExhaustiveInstanceJsonId"], "ExhaustiveInstanceJson", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstance_EntityAnalysisModelId_EntityAnalysi", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstance_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [CheckConstraint("CK_ESI_DatasetReference",
        "(COALESCE(\"DataSourceId\", 0) = 2 AND ((\"ExhaustiveInstanceCsvId\" IS NOT NULL)::int + (\"ExhaustiveInstanceJsonId\" IS NOT NULL)::int) = 1) OR (COALESCE(\"DataSourceId\", 0) <> 2 AND \"ExhaustiveInstanceCsvId\" IS NULL AND \"ExhaustiveInstanceJsonId\" IS NULL)")]
    [TableIndex("IX_ExhaustiveSearchInstance_EntityAnalysisModelId_Deleted", ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_ExhaustiveSearchInstance_ExhaustiveInstanceCsvId", ["ExhaustiveInstanceCsvId"])]
    [TableIndex("IX_ExhaustiveSearchInstance_ExhaustiveInstanceJsonId", ["ExhaustiveInstanceJsonId"])]
    [TableIndex("IX_ExhaustiveSearchInstance_Guid", ["Guid"])]
    [TableIndex("IX_ExhaustiveSearchInstance_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstance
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public byte? Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(4)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(5)]
        public byte? ReportTable { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(6)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ModelsSinceBest { get; set; }

        [Column(Order = 9)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(8)]
        public Guid Guid { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string Name { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How far the training run has got, counting up through the pipeline. 0=Awaiting Server, 1=Query for base case data, 2=Calculating statistics for base case, 3=Normalising data for unsupervised learning, 4=Unsupervised training, 5=Unsupervised training recall, 6=Unsupervised training statistics creation, 7=Query for class filter data, 8=Statistics for class filter data, 9=Shuffling data, 10=Normalising data, 11=Over sampling or symmetric sampling, 12=Storing final data, 13=Correlation analysis, 14=Multicollinearity analysis, 15=Supervised learning, 16=Finished, 17=Finished no class available, 18=Stopping, 19=Stopped, 20=No data found for the configured data source. 16, 17, 19, 20 and anything above 20 are terminal; a run is only picked up by a server while it is still 0. Performance charts are only meaningful from 14 onwards.")]
        [Key(10)]
        public byte? StatusId { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Models { get; set; }

        [Column(Order = 19)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(12)]
        public double? Score { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public int? TopologyComplexity { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(16)]
        public byte[] Object { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(17)]
        public byte? Deleted { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string DeletedUser { get; set; }

        [Column(Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 27)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string CreatedUser { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? Version { get; set; }

        [Column(Order = 29)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? InheritedId { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public byte? Anomaly { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(24)]
        public double AnomalyProbability { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(25)]
        public byte? Filter { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(26)]
        public string FilterSql { get; set; }

        [Column(Order = 14)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(27)]
        public string FilterJson { get; set; }

        [Column(Order = 16)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(28)]
        public string FilterTokens { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(29)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceId", CanBeNull = true)]
        [Key(30)]
        public IEnumerable<ExhaustiveSearchInstanceTrialInstance> ExhaustiveSearchInstanceTrialInstance { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceId", CanBeNull = true)]
        [Key(31)]
        public IEnumerable<ExhaustiveSearchInstanceVariable> ExhaustiveSearchInstanceVariable { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceId", CanBeNull = true)]
        [Key(32)]
        public IEnumerable<ExhaustiveSearchInstanceData> ExhaustiveSearchInstanceData { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [Key(33)]
        public int? ImportId { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [Key(34)]
        public string CategoricalOptionsJson { get; set; }

        [Association(ThisKey = "Id", OtherKey = "ExhaustiveSearchInstanceId", CanBeNull = true)]
        [Key(35)]
        public IEnumerable<ExhaustiveSearchInstanceCategoricalField> ExhaustiveSearchInstanceCategoricalField
        {
            get;
            set;
        }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [Nullable]
        [Key(36)]
        public int? AnomalyAlgorithmId { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [Key(37)]
        public string AnomalyParametersJson { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [Key(38)]
        public string AnomalyReportJson { get; set; }

        [Column(Order = 43)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("0")]
        [Key(40)]
        public byte? DataSourceId { get; set; }

        [Column(Order = 44)]
        [ColumnType("integer")]
        [Nullable]
        [Key(41)]
        public int? ExhaustiveInstanceCsvId { get; set; }

        [Column(Order = 45)]
        [ColumnType("integer")]
        [Nullable]
        [Key(42)]
        public int? ExhaustiveInstanceJsonId { get; set; }

        [Column(Order = 35)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(43)]
        public double? BaseRate { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(44)]
        public ExhaustiveCalibrationMethod? CalibrationMethodId { get; set; }

        [Column(Order = 37)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("1")]
        [Key(45)]
        public byte? Bootstrap { get; set; }

        [Column(Order = 38)]
        [ColumnType("integer")]
        [Nullable]
        [Key(46)]
        public int? BootstrapRowsAdded { get; set; }

        [Column(Order = 39)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(47)]
        public string BootstrapMethod { get; set; }

        [Column(Order = 40)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnDefault("30000")]
        [Key(48)]
        public int? BootstrapTo { get; set; }

        [Column(Order = 41)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnDefault("1")]
        [Key(49)]
        public double? BootstrapWeightFactor { get; set; }

        [Column(Order = 42)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnDefault("0.1")]
        [Key(50)]
        public double? ChallengerModelBaseProbability { get; set; }

        [Column(Order = 46)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Exhaustive Search Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(51)]
        public string Description { get; set; }

        [Column(Order = 47)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The score at or above which this Exhaustive Adaptation's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved.")]
        [Key(52)]
        public double? MonitoringThreshold { get; set; }
    }
}