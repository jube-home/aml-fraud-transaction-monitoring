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
        "One message in a conversation, with its role, its content and an embedding for semantic search. A row marked IsCompact is a compaction summary standing in for the span of messages up to CompactedToAskJoobyMessageId rather than something anybody said.")]
    [PrimaryKeyConstraint("PK_AskJoobyMessage")]
    [ForeignKeyConstraint("FK_AskJoobyMessage_AskJoobyConversationId_AskJoobyConversation_", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [TableIndex("IX_AskJoobyMessage_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyMessage_AskJoobyRunId", ["AskJoobyRunId"])]
    [TableIndex("IX_AskJoobyMessage_Content_Trgm", ["(lower(\"Content\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_AskJoobyMessage_Content_Tsv", ["(to_tsvector('english', \"Content\"))"], Method = "gin")]
    [TableIndex("IX_AskJoobyMessage_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_AskJoobyMessage_Embedding_Hnsw", ["Embedding vector_cosine_ops"], Method = "hnsw",
        Predicate = "\"Embedding\" IS NOT NULL")]
    [TableIndex("IX_AskJoobyMessage_EntryTypeId", ["EntryTypeId"])]
    [TableIndex("IX_AskJoobyMessage_IsCompact", ["IsCompact"])]
    public class AskJoobyMessage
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
        [ColumnType("smallint")]
        [Nullable]
        [Key(2)]
        public byte? RoleId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Content { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [Key(5)]
        public byte EntryTypeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? AskJoobyRunId { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(7)]
        public bool? IsCompact { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? CompactedToAskJoobyMessageId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The AgentToolIcon id of the icon drawn beside a Step pill for the tool it narrates, for example the id of Database for RunSqlQuery. Null for every other entry kind, and for steps recorded before icons existed.")]
        [Key(9)]
        public int? IconId { get; set; }

        [Column(Order = 10)]
        [ColumnType("boolean")]
        [Nullable]
        [ColumnComment(
            "True when this User message was sent while Jooby was already replying to this conversation -- persisted exactly like any other message. NULL for every other message.")]
        [Key(10)]
        public bool? IsNudge { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The narrated exchange (tool arguments/result or delegated sub-agent reply) that backs the expand/collapse pill for a Step, Delegation, Handoff, Validation or Revision entry, exactly as streamed live. Null for every other entry kind, and for entries recorded before this column existed.")]
        [Key(11)]
        public string Detail { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, SkipOnEntityFetch = true, Order = 8)]
        [ColumnType("vector(1024)")]
        [Nullable]
        [IgnoreMember]
        public string Embedding { get; set; }
    }
}