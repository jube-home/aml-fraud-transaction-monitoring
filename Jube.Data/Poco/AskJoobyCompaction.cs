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
        "The record of a conversation being compacted: what the compacted span said before and after, how many messages and characters it covered, how long it took, and the embedding that makes the original text searchable afterwards. This is what lets compaction be aggressive, because nothing summarised away is actually lost.")]
    [PrimaryKeyConstraint("PK_AskJoobyCompaction")]
    [ForeignKeyConstraint("FK_AskJoobyCompaction_AskJoobyConversationId_AskJoobyConversati", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyCompaction_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyCompaction_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyCompaction_Before_Tsv", ["(to_tsvector('english', \"Before\"))"], Method = "gin")]
    [TableIndex("IX_AskJoobyCompaction_Embedding_Hnsw", ["Embedding vector_cosine_ops"], Method = "hnsw",
        Predicate = "\"Embedding\" IS NOT NULL")]
    [TableIndex("IX_AskJoobyCompaction_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_AskJoobyCompaction_TenantRegistryId", ["TenantRegistryId"])]
    public class AskJoobyCompaction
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
        [ColumnType("uuid")]
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? AskJoobyMessageId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? CompactedToAskJoobyMessageId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? MessageCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? BeforeCharacters { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? AfterCharacters { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string Before { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string After { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? DurationMs { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? CreatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, SkipOnEntityFetch = true, Order = 15)]
        [ColumnType("vector(1024)")]
        [Nullable]
        [IgnoreMember]
        public string Embedding { get; set; }
    }
}