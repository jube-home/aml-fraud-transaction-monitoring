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
        "Transactions an analyst has pinned in the Case Key Journal of a Case. A pinned transaction stays at the top of the journal in every lens and window and travels with the case as a fact, so everyone working the case sees the same ones. One row per case and transaction; unpinning sets Pinned to 0 rather than removing the row.")]
    [PrimaryKeyConstraint("PK_CaseKeyJournalPin")]
    [ForeignKeyConstraint("FK_CaseKeyJournalPin_CaseId_Case_Id", ["CaseId"], "Case", ["Id"],
        OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseKeyJournalPin_CaseId_Guid", ["CaseId", "EntityAnalysisModelInstanceEntryGuid"], Unique = true)]
    public class CaseKeyJournalPin
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the pin.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The Case the transaction is pinned on; the pins are removed with the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The archived transaction that is pinned, matching EntityAnalysisModelInstanceEntryGuid on Archive.")]
        [Key(2)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("1 while the transaction is pinned, 0 once it has been unpinned.")]
        [Key(3)]
        public byte Pinned { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who first pinned the transaction.")]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the transaction was first pinned (UTC).")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who last pinned or unpinned the transaction.")]
        [Key(6)]
        public string UpdatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the transaction was last pinned or unpinned (UTC).")]
        [Key(7)]
        public DateTime UpdatedDate { get; set; }
    }
}