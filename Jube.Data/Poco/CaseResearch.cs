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
        "Research captured on a case: a topic, what was found, and the sources the findings rely on. Append-only and rolled up to the case key and value like notes, but a record of its own, not a kind of note.")]
    [PrimaryKeyConstraint("PK_CaseResearch")]
    [ForeignKeyConstraint("FK_CaseResearch_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseResearch_CaseId_Id", ["CaseId", "Id"])]
    [TableIndex("IX_CaseResearch_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    public class CaseResearch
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
        [ColumnComment("The case the research was captured on; tenant and role visibility follow the case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case so research is listed by Case Key and Value.")]
        [Key(2)]
        public string CaseKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Copied from the case.")]
        [Key(3)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The topic or question researched, up to 500 characters.")]
        [Key(4)]
        public string Topic { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("What the research found, sanitised like a note.")]
        [Key(5)]
        public string Findings { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Who captured it. 1 User (a person, through the Decide Research lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.")]
        [Key(6)]
        public int SourceId { get; set; } = 1;

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user the research was captured by or, for AskJooby, for.")]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(9)]
        public Case Case { get; set; }
    }
}