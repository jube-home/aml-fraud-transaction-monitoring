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
        "Audit history for EntityAnalysisModelGatewayRule. On update the superseded EntityAnalysisModelGatewayRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelGatewayRuleId points back at the live row. See EntityAnalysisModelGatewayRule for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelGatewayRuleVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelGatewayRuleVersion_EntityAnalysisModelGat",
        ["EntityAnalysisModelGatewayRuleId"], "EntityAnalysisModelGatewayRule", ["Id"])]
    public class EntityAnalysisModelGatewayRuleVersion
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
        public int? EntityAnalysisModelGatewayRuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? Priority { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string BuilderRuleScript { get; set; }

        [Column(Order = 6)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(5)]
        public string Json { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string Name { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? MaxResponseElevation { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? Version { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(12)]
        public byte? Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string DeletedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? InheritedId { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(16)]
        public byte? Locked { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public int? ActivationCounter { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(18)]
        public DateTime? ActivationCounterDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [Key(19)]
        public string CoderRuleScript { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(20)]
        public byte? RuleScriptTypeId { get; set; }

        [Column(Order = 22)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(21)]
        public double? GatewaySample { get; set; }

        [Column(Order = 23)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(22)]
        public Guid Guid { get; set; }

        [Column(Order = 26)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(23)]
        public long? EvaluationCounter { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Gateway Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelGatewayRule.")]
        [Key(24)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}