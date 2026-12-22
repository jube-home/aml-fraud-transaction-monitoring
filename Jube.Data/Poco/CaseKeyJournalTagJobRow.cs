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
        "The Tags a transaction had before a job changed it, kept so that the job can be undone. One row for each transaction the job changed.")]
    [PrimaryKeyConstraint("PK_CaseKeyJournalTagJobRow")]
    [ForeignKeyConstraint("FK_CaseKeyJournalTagJobRow_CaseKeyJournalTagJobId_CaseKeyJourna", ["CaseKeyJournalTagJobId"],
        "CaseKeyJournalTagJob", ["Id"], OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseKeyJournalTagJobRow_Job", ["CaseKeyJournalTagJobId", "Id"])]
    public class CaseKeyJournalTagJobRow
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the record.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The job that changed the transaction; the rows are removed with the job.")]
        [Key(1)]
        public long CaseKeyJournalTagJobId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The archived transaction that was changed.")]
        [Key(2)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The Tag names it carried before, as a JSON array.")]
        [Key(3)]
        public string PreviousTagJson { get; set; }
    }
}