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
    [TableComment("Files attached to a conversation or produced by it, with the bytes in Object.")]
    [PrimaryKeyConstraint("PK_AskJoobyFile")]
    [ForeignKeyConstraint("FK_AskJoobyFile_AskJoobyConversationId_AskJoobyConversation_Id", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [TableIndex("IX_AskJoobyFile_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyFile_AskJoobyMessageId", ["AskJoobyMessageId"])]
    [TableIndex("IX_AskJoobyFile_ParentAskJoobyFileId", ["ParentAskJoobyFileId"])]
    public class AskJoobyFile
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
        [ColumnType("bytea")]
        [Nullable]
        [Key(2)]
        public byte[] Object { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string ContentType { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(5)]
        public string Extension { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? Size { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? AskJoobyMessageId { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What the file is: 1 uploaded by a person, 2 text extracted from an uploaded PDF, 3 an image lifted from an uploaded PDF, 4 produced by Jooby for download. Null on a row with no recorded kind, which is an uploaded text file or a produced file.")]
        [Key(14)]
        public short? KindId { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "For text or an image lifted from an uploaded PDF, the Id of that PDF in this table. Null for every file a person uploaded or Jooby produced. A file with a parent is never listed or downloaded on its own and is deleted with its parent.")]
        [Key(15)]
        public int? ParentAskJoobyFileId { get; set; }

        [Association(ThisKey = "AskJoobyConversationId", OtherKey = "Id", CanBeNull = true)]
        [Key(13)]
        public AskJoobyConversation AskJoobyConversation { get; set; }
    }
}