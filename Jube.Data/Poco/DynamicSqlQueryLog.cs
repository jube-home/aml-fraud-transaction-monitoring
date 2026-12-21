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
        "The audit of every dynamic SQL statement Ask Jooby has run or had rejected, recording the statement as it was actually rendered after table substitution rather than as the model wrote it, who ran it, whether it succeeded, how long it took and how many rows it returned.")]
    [PrimaryKeyConstraint("PK_DynamicSqlQueryLog")]
    [ForeignKeyConstraint("FK_DynamicSqlQueryLog_AskJoobyConversationId_AskJoobyConversati", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [TableIndex("IX_DynamicSqlQueryLog_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_DynamicSqlQueryLog_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_DynamicSqlQueryLog_CreatedUser", ["CreatedUser"])]
    [TableIndex("IX_DynamicSqlQueryLog_CreatedUser_Trgm", ["(lower(\"CreatedUser\")) gin_trgm_ops"], Method = "gin")]
    public class DynamicSqlQueryLog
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
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Sql { get; set; }

        [Column(Order = 5)]
        [ColumnType("boolean")]
        [NotNull]
        [Key(4)]
        public bool Succeeded { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? RowCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [NotNull]
        [Key(6)]
        public long DurationMs { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string ErrorMessage { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }
    }
}