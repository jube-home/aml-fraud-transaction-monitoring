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
        "A source a research record relies on. One research has many. The address is stored as written and never fetched.")]
    [PrimaryKeyConstraint("PK_CaseResearchCitation")]
    [ForeignKeyConstraint("FK_CaseResearchCitation_CaseResearchId_CaseResearch_Id", ["CaseResearchId"], "CaseResearch",
        ["Id"])]
    [TableIndex("IX_CaseResearchCitation_CaseResearchId", ["CaseResearchId"])]
    public class CaseResearchCitation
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
        [ColumnComment("The research this source belongs to.")]
        [Key(1)]
        public int CaseResearchId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(300)")]
        [Nullable]
        [ColumnComment("Optional title of the source, up to 300 characters.")]
        [Key(2)]
        public string Title { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment(
            "The http or https address of the source, up to 2000 characters, no credentials. Never fetched by Jube.")]
        [Key(3)]
        public string Url { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the source was retrieved. Defaults to the time it was captured.")]
        [Key(4)]
        public DateTime RetrievedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Association(ThisKey = "CaseResearchId", OtherKey = "Id", CanBeNull = false)]
        [Key(7)]
        public CaseResearch CaseResearch { get; set; }
    }
}