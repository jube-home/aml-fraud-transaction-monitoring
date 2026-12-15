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
        "A supervisor's recorded grant that lets the holder of a case leave its current status, or close it, while checklist items that are shown are still not ticked. The grant is consumed by the move that uses it. Joins Case by CaseId. A grant is valid only while the case is still in CaseWorkflowStatusGuid; once the case has left that status the grant is dead and is never consumed. The override does not tick any item. The case holder can never grant one, and the user who granted it can never be the user who consumes it.")]
    [PrimaryKeyConstraint("PK_CaseChecklistOverride")]
    [TableIndex("IX_CaseChecklistOverride_CaseId", ["CaseId"])]
    [TableIndex("UX_CaseChecklistOverride_OpenGrant", ["CaseId", "CaseWorkflowStatusGuid"], Unique = true,
        Predicate = "\"ConsumedDate\" IS NULL")]
    public class CaseChecklistOverride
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
        [ColumnComment("The case the grant is for, matching Case.Id.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The status the case was in when the grant was made; the grant is valid only while the case remains in it.")]
        [Key(2)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The mandatory reason the supervisor gave for overriding the gate.")]
        [Key(3)]
        public string Reason { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON array of the items, with CaseChecklistItem Id and name, that were shown and not ticked when the grant was made.")]
        [Key(4)]
        public string OpenItemsJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The supervisor who granted the override; needs permission 71 and must not be the holder of the case.")]
        [Key(5)]
        public string GrantedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the supervisor granted the override (UTC).")]
        [Key(6)]
        public DateTime GrantedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the move that used the grant took place; null while the grant is still open. At most one grant per case and status is open at a time.")]
        [Key(7)]
        public DateTime? ConsumedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user whose status move or close consumed the grant; never the user who granted it.")]
        [Key(8)]
        public string ConsumedUser { get; set; }
    }
}