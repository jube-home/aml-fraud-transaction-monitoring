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
        "One checklist item as it stands on one case. A row is created only when the item is first shown on the case, from a CaseWorkflowChecklistItem of the checklists carried by the status the case is in, and is never deleted: an item whose show condition later fails is marked hidden, and a ticked item stays ticked. Names and Priority are copied from the definition when the item is first shown so that the case keeps its history if the definition is edited.")]
    [PrimaryKeyConstraint("PK_CaseChecklistItem")]
    [TableIndex("IX_CaseChecklistItem_CaseId_Status_Shown", ["CaseId", "CaseWorkflowStatusGuid"],
        Predicate = "\"StateId\" = 1")]
    [TableIndex("IX_CaseChecklistItem_OpenSlaDue", ["DueDate", "Id"],
        Predicate = "\"StateId\" = 1 AND \"SlaBreachedDate\" IS NULL AND \"DueDate\" IS NOT NULL")]
    [TableIndex("UX_CaseChecklistItem_CaseId_CaseWorkflowChecklistItemGuid",
        ["CaseId", "CaseWorkflowChecklistItemGuid"], Unique = true)]
    public class CaseChecklistItem
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case the item is on. Joins Case on Id.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The definition the item came from. Joins CaseWorkflowChecklistItem on Guid. A case holds at most one row per definition.")]
        [Key(2)]
        public Guid CaseWorkflowChecklistItemGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The checklist the definition belonged to when the item was first shown. Joins CaseWorkflowChecklist on Guid.")]
        [Key(3)]
        public Guid CaseWorkflowChecklistGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The status the case was in when the item was first shown. Only the items of the status the case is currently in count towards leaving it; rows of earlier statuses are kept as history.")]
        [Key(4)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The name of the checklist when the item was first shown.")]
        [Key(5)]
        public string ChecklistName { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The name of the item when it was first shown.")]
        [Key(6)]
        public string ItemName { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The Priority of the item when it was first shown; a lower number is listed first.")]
        [Key(7)]
        public int Priority { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Where the item stands on the case: 1 Shown, the item is required and not yet ticked; 2 Hidden, the item is not required because its show condition is false or its definition is no longer in force; 3 Done, the item has been ticked and stays visible and ticked even if its show condition later fails.")]
        [Key(8)]
        public byte StateId { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "UTC. When the item was first shown on the case. The SLA clock starts here and is not restarted if the item is hidden and shown again.")]
        [Key(9)]
        public DateTime FirstShownDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the item was most recently shown on the case.")]
        [Key(10)]
        public DateTime ShownDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. FirstShownDate plus the SlaMinutes of the definition, fixed when the item is first shown. Blank when the item has no SLA. An item that is not Done after this time has breached its SLA; one that is Done after it was completed late.")]
        [Key(11)]
        public DateTime? DueDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the item was ticked, blank unless StateId is 3.")]
        [Key(12)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who ticked the item, blank unless StateId is 3.")]
        [Key(13)]
        public string CompletedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the show condition of the item was last evaluated for the case.")]
        [Key(14)]
        public DateTime? LastEvaluatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "The UTC time at which the SLA breach of the item was first recorded, either by a reconcile, by the engine sweep or when the item was ticked after its DueDate. It is set once and never cleared, so the breach is recorded on the case timeline exactly once. Null means no breach has been recorded.")]
        [Key(17)]
        public DateTime? SlaBreachedDate { get; set; }
    }
}