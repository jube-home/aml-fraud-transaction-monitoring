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
        "One run of a reprocessing rule, claimed by a server, recording how much was available, sampled, matched and processed, and where it got to.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelReprocessingRuleInstance")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisMo",
        ["EntityAnalysisModelReprocessingRuleId"], "EntityAnalysisModelReprocessingRule", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisMo",
        ["EntityAnalysisModelReprocessingRuleId", "Deleted"])]
    public class EntityAnalysisModelReprocessingRuleInstance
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
        public int? EntityAnalysisModelReprocessingRuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How far the reprocessing instance has got. 0=Not Allocated, 1=Allocated, 2=Initial Count, 3=Processing, 4=Completed, 5=Failed. An instance is only picked up by a server while it is still 0, at which point it is set to 1.")]
        [Key(2)]
        public byte? StatusId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? AvailableCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? SampledCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? MatchedCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? ProcessedCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? ErrorCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(12)]
        public byte? Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string CreatedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int Version { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int InheritedId { get; set; }

        [Column("WindowFromDate", Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC-naive reference date. Start of the window the run read: the newest archived reference date of the model less the rule's interval, fixed when the engine claimed the run. Null for a run made before this was recorded or not yet claimed.")]
        [Key(20)]
        public DateTime? WindowFromDate { get; set; }

        [Column("WindowToDate", Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "End of the window the run read: the newest archived reference date of the model when the engine claimed the run.")]
        [Key(21)]
        public DateTime? WindowToDate { get; set; }

        [Column("SnapshotDate", Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. Only archive records created at or before this moment were read, so records archived while the run was working are left out.")]
        [Key(22)]
        public DateTime? SnapshotDate { get; set; }

        [Column("RuleScriptTypeId", Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which form of the rule the run used. 1=Builder, 2=Coder. A copy taken when the run was claimed.")]
        [Key(23)]
        public byte? RuleScriptTypeId { get; set; }

        [Column("RuleScript", Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The rule text the run tested each record against, as the user wrote it. A copy taken when the run was claimed, so it stays true after the rule is edited.")]
        [Key(24)]
        public string RuleScript { get; set; }

        [Column("ReprocessingSample", Order = 25)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Percentage, 0 to 100, of records in the window drawn at random before the rule was tested. A copy taken when the run was claimed.")]
        [Key(25)]
        public double? ReprocessingSample { get; set; }

        [Column("RewrittenCount", Order = 26)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Matched records whose replay differed from the archived record and were rewritten.")]
        [Key(26)]
        public long? RewrittenCount { get; set; }

        [Column("UnchangedCount", Order = 27)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Matched records whose replay equalled the archived record and were left as they were.")]
        [Key(27)]
        public long? UnchangedCount { get; set; }

        [Column("NoGatewayMatchCount", Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("Matched records left as they were because the replay matched no Gateway Rule.")]
        [Key(28)]
        public long? NoGatewayMatchCount { get; set; }

        [Column("PartialHistoryCount", Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "Matched records where an abstraction kept its archived value, or was computed over partial history, because the cache no longer covers its window.")]
        [Key(29)]
        public long? PartialHistoryCount { get; set; }

        [Column("FailureCategoryId", Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Why a failed run failed. 1=Unexpected error, 2=Rule could not be loaded, 3=Rule empty or does not parse, 4=Rule does not compile, 5=Compiled rule has no Match function, 6=Interval not valid. Null unless StatusId is 5.")]
        [Key(30)]
        public byte? FailureCategoryId { get; set; }

        [Association(ThisKey = "EntityAnalysisModelReprocessingRuleId",
            OtherKey = "Id", CanBeNull = true)]
        [Key(19)]
        public EntityAnalysisModelReprocessingRule EntityAnalysisModelReprocessingRule { get; set; }
    }
}