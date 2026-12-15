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
        "A gateway rule: evaluated before the model does any work, to decide whether this transaction is processed at all and at what maximum elevation. The cheapest place to stop traffic.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelGatewayRule")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelGatewayRule_EntityAnalysisModelId_EntityA", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelGatewayRule_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelGatewayRule_EntityAnalysisModelId_Deleted",
        ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelGatewayRule_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelGatewayRule_ImportId", ["ImportId"])]
    public class EntityAnalysisModelGatewayRule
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
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(2)]
        public double? Priority { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string BuilderRuleScript { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string Json { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? MaxResponseElevation { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(8)]
        public byte? Active { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? Version { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? InheritedId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(15)]
        public byte? Locked { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? ActivationCounter { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? ActivationCounterDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string CoderRuleScript { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(19)]
        public byte? RuleScriptTypeId { get; set; }

        [Column(Order = 21)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(20)]
        public double? GatewaySample { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(21)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 22)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(22)]
        public Guid Guid { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(23)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(24)]
        public string UpdatedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(25)]
        public int? ImportId { get; set; }

        [Column(Order = 26)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(26)]
        public long? EvaluationCounter { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(27)]
        public byte? Compiled { get; set; }

        [Column(Order = 28)]
        [ColumnType("text")]
        [Nullable]
        [Key(28)]
        public string CompileError { get; set; }

        [Column(Order = 29)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Gateway Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(29)]
        public string Description { get; set; }
    }
}