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
        "Append-only audit of everything that happens to the checklist items of a case: shown, hidden, ticked, unticked, failed validation, the gate blocking or being overridden or bypassed, and SLA breach. A row is never deleted and is never changed after it is written, apart from CaseEventId being set once when the matching timeline row has been written. Shown and hidden rows are also written to the case timeline as CaseEvent rows, linked by CaseEventId.")]
    [PrimaryKeyConstraint("PK_CaseChecklistEvent")]
    [TableIndex("IX_CaseChecklistEvent_CaseId_CreatedDate", ["CaseId", "CreatedDate"])]
    [TableIndex("IX_CaseChecklistEvent_CreatedDate", ["CreatedDate"])]
    public class CaseChecklistEvent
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
        [ColumnComment("The case the action happened on. Joins Case on Id.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The CaseChecklistItem the action was on. Blank for actions that are about the case as a whole, such as the gate blocking a move.")]
        [Key(2)]
        public long? CaseChecklistItemId { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("The definition of the item the action was on, when there is one.")]
        [Key(3)]
        public Guid? CaseWorkflowChecklistItemGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "What happened: 1 Shown, 2 Hidden, 3 Checked, 4 Unchecked, 5 ValidationFailed, 6 GateBlocked, 7 GateOverridden, 8 GateBypassed, 9 SlaBreached.")]
        [Key(4)]
        public byte ActionId { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Who did it: a user name, or System, Case creation, Case escalation or AskJooby when no person did.")]
        [Key(5)]
        public string Actor { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the action happened.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Why or how: the outcome of the show or validate SQL, the reason a supervisor gave for an override, or the items that were still open when the gate acted.")]
        [Key(7)]
        public string Detail { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The CaseEvent row written to the case timeline for this action, when there is one. Joins CaseEvent on Id.")]
        [Key(8)]
        public int? CaseEventId { get; set; }
    }
}