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
        "An override of one named activation rule for one key value, suppressing or forcing it until DeleteExpiryDate. OverrideKind says which.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelActivationRuleSuppression")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelActivationRuleSuppression_ImportId_Import", ["ImportId"], "Import",
        ["Id"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleOverride_ImportId", ["ImportId"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleOverride_Key_Value_Model",
        ["OverrideKey", "OverrideKeyValue", "EntityAnalysisModelGuid", "EntityAnalysisModelActivationRuleName"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleSuppression_EntityAnalysisM", ["EntityAnalysisModelGuid"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleSuppression_Guid", ["Guid"])]
    public class EntityAnalysisModelActivationRuleOverride
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 16)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 2)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? Version { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string DeletedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(7)]
        public byte? Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string OverrideKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string OverrideKeyValue { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string EntityAnalysisModelActivationRuleName { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int InheritedId { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = false)]
        [Key(12)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? ImportId { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? DeleteExpiryDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Direction of the override. 0=Suppress, preventing the rule from activating; 1=Force, activating it regardless. Force is only available on a rule that opted into it.")]
        [Key(15)]
        public byte? OverrideKind { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 12)]
        [ColumnType("uuid")]
        [Nullable]
        [IgnoreMember]
        public Guid? Guid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}