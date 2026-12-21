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
        "A note written by a person auditing one result of a replay. A result has any number of notes; a note is never changed or removed.")]
    [PrimaryKeyConstraint("PK_CaseAgentReplayResultNote")]
    [TableIndex("IX_CaseAgentReplayResultNote_Result", ["CaseAgentReplayResultId", "Id"])]
    public class CaseAgentReplayResultNote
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
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The audited result. Joins CaseAgentReplayResult on Id.")]
        [Key(1)]
        public long CaseAgentReplayResultId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment("The note, as written.")]
        [Key(2)]
        public string Note { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [Key(3)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(4)]
        public DateTime CreatedDate { get; set; }
    }
}