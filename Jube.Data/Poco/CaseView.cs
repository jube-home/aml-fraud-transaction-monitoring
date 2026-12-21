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
        "The last time each user looked at each Case, and what they saw: the newest case event and the risk assessment in force. It is what lets the Cases page say what has changed on a case since the user last looked, which is how a case that has come back to someone reads as new work and not noise. One row per user and case; peeking or opening a case refreshes it.")]
    [PrimaryKeyConstraint("PK_CaseView")]
    [ForeignKeyConstraint("FK_CaseView_CaseId_Case_Id", ["CaseId"], "Case", ["Id"],
        OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseView_CaseId_User", ["CaseId", "User"], Unique = true)]
    [TableIndex("IX_CaseView_User", ["User"])]
    public class CaseView
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the view record.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The Case that was viewed; the record is removed with the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who viewed the case.")]
        [Key(2)]
        public string User { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the user last looked at the case (UTC).")]
        [Key(3)]
        public DateTime LastViewedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Identity of the newest case event that existed when the user last looked; events with a higher identity are what is new to them. Null when the case had no events.")]
        [Key(4)]
        public int? LastViewedCaseEventId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Sequence of the risk assessment in force when the user last looked; a higher current sequence means the risk has been recomputed since. Null when the case had no assessment.")]
        [Key(5)]
        public int? LastViewedRiskSequence { get; set; }
    }
}