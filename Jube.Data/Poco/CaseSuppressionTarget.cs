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
        "What a request asks to suppress or force: a whole model (RuleName null) or one activation rule on a model. Once applied, AppliedOverrideId points at the row created in EntityAnalysisModelOverride (no RuleName) or EntityAnalysisModelActivationRuleOverride (RuleName set).")]
    [PrimaryKeyConstraint("PK_CaseSuppressionTarget")]
    [ForeignKeyConstraint("FK_CaseSuppressionTarget_CaseSuppressionId_CaseSuppression_Id", ["CaseSuppressionId"],
        "CaseSuppression", ["Id"])]
    [TableIndex("IX_CaseSuppressionTarget_AppliedOverrideId", ["AppliedOverrideId"])]
    [TableIndex("IX_CaseSuppressionTarget_CaseSuppressionId", ["CaseSuppressionId"])]
    public class CaseSuppressionTarget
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
        [NotNull]
        [ColumnComment("The request the target belongs to, matching CaseSuppression.Id.")]
        [Key(1)]
        public int CaseSuppressionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The model, by Guid.")]
        [Key(2)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The model name when the request was made, so the request reads after a rename.")]
        [Key(3)]
        public string EntityAnalysisModelName { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The activation rule name, or null for the whole model.")]
        [Key(4)]
        public string RuleName { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How the override acts. 0 Suppress, 1 Force (permission 62), the same values as the override tables.")]
        [Key(5)]
        public int OverrideKindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Id of the override row created or found already in force when the request was approved; null until applied.")]
        [Key(6)]
        public int? AppliedOverrideId { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the override was created from the target (UTC). Null until the request is applied.")]
        [Key(7)]
        public DateTime? AppliedDate { get; set; }
    }
}