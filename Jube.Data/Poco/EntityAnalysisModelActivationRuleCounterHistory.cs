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
        "Periodic snapshots of an activation rule's evaluation and activation counters per instance, which is what the activation rate over time is drawn from.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelActivationRuleCounterHistory")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelActivationRuleCounterHistory_EntityAnalys",
        ["EntityAnalysisModelActivationRuleId"], "EntityAnalysisModelActivationRule", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleCounterHistory_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelActivationRuleCounterHistory_EntityAnalys",
        ["EntityAnalysisModelActivationRuleId"])]
    public class EntityAnalysisModelActivationRuleCounterHistory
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
        public int? EntityAnalysisModelActivationRuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(2)]
        public long? EvaluationCounter { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? ActivationCounter { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Instance { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? ForcedActivationCounter { get; set; }
    }
}