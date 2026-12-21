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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Audit history for EntityAnalysisModelAbstractionRule. On update the superseded EntityAnalysisModelAbstractionRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelAbstractionRuleId points back at the live row. See EntityAnalysisModelAbstractionRule for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelAbstractionRuleVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelAbstractionRuleVersion_EntityAnalysisMode",
        ["EntityAnalysisModelAbstractionRuleId"], "EntityAnalysisModelAbstractionRule", ["Id"])]
    public class EntityAnalysisModelAbstractionRuleVersion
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
        public int? EntityAnalysisModelAbstractionRuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string BuilderRuleScript { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.")]
        [Key(5)]
        public string SearchKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The aggregation computed over the matched historic transactions. 1=Count, 2=Distinct Count, 3=Sum, 4=Average, 5=Median, 6=Kurtosis, 7=Skew, 8=Standard Deviation, 11=Mode, 12=Same Count, 13=Actual Value, 14=Max, 15=Min, 16=Since, 17=Geometric Mean, 18=Harmonic Mean, 19=Trimmed Mean, 20=Winsorised Mean, 21=Exponentially Weighted Mean, 22=Root Mean Square, 23=Variance, 24=Range, 25=Interquartile Range, 26=Percentile, 27=Median Absolute Deviation, 28=Mean Absolute Deviation, 29=Coefficient Of Variation, 30=Entropy, 31=Gini Coefficient, 32=Nth Value, 33=First To Last Change, 34=Largest Step, 35=Count Above, 36=Count Below, 37=Share Above, 38=Sum Above, 39=Longest Run Above, 40=Last Value Z-Score, 41=Last Value Modified Z-Score, 42=Last Value Percentile Rank, 43=Last Value To Mean Ratio, 44=Trend Slope, 45=Autocorrelation, 46=Cursor Result (the number the rule assigned to Cursor.Result during the scan). The numbering is not contiguous: 9 and 10 are not in use. Functions 17 to 45 read their static parameters from SearchFunctionParameters.")]
        [Key(6)]
        public int? SearchFunctionTypeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string SearchInterval { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string SearchFunctionKey { get; set; }

        [Column(Order = 12)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(10)]
        public string Json { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(11)]
        public byte? Active { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(12)]
        public byte? Locked { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int SearchValue { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(14)]
        public byte? Search { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string CreatedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? InheritedId { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? Version { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(18)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string DeletedUser { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(20)]
        public byte? Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(21)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(22)]
        public byte? ReportTable { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public byte? Offset { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Which part of the matched set of historic transactions the aggregation is taken over. 1=First, 2=Last, 3=Skip First, 4=Take Last.")]
        [Key(24)]
        public byte? OffsetTypeId { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(25)]
        public int? OffsetValue { get; set; }

        [Column(Order = 27)]
        [ColumnType("text")]
        [Nullable]
        [Key(26)]
        public string CoderRuleScript { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(27)]
        public byte? RuleScriptTypeId { get; set; }

        [Column(Order = 29)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(28)]
        public Guid Guid { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("1")]
        [ColumnComment(
            "Order in which the cache records for the Search Key are presented to the rule cursor, the Offset reduction and the aggregation function. 1=Ascending (oldest first, the default), 2=Descending (most recent first). Null is treated as 1. The fetch itself is unchanged: it is always the most recent records up to the Search Key fetch limit.")]
        [Key(29)]
        public byte? IterationOrderId { get; set; }

        [Column(Order = 33)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "Static parameters for the aggregation function selected by SearchFunctionTypeId, as a JSON object of parameter name to number, with 1 or 0 for a true or false parameter, for example {\"trimFraction\": 0.1}. Null or empty uses the default of every parameter. Only functions numbered 17 and above take parameters.")]
        [DataType(DataType.BinaryJson)]
        [Key(30)]
        public string SearchFunctionParameters { get; set; }

        [Column(Order = 34)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Abstraction Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelAbstractionRule.")]
        [Key(31)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 30)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}