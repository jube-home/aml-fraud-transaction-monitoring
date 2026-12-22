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
        "The Salt Lick: durable memories the assistant or a user has laid down, each with a scope, a kind and an embedding so it can be recalled semantically. A memory scoped to a user is only ever recalled for that user; a system memory is recalled for everyone in the tenant.")]
    [PrimaryKeyConstraint("PK_AskJoobyMemory")]
    [ForeignKeyConstraint("FK_AskJoobyMemory_AskJoobyConversationId_AskJoobyConversation_I", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyMemory_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyMemory_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyMemory_Content_Tsv", ["(to_tsvector('english', \"Content\"))"], Method = "gin")]
    [TableIndex("IX_AskJoobyMemory_Embedding_Hnsw", ["Embedding vector_cosine_ops"], Method = "hnsw",
        Predicate = "\"Embedding\" IS NOT NULL")]
    [TableIndex("IX_AskJoobyMemory_ExpiresAt", ["ExpiresAt"])]
    [TableIndex("IX_AskJoobyMemory_TenantRegistryId_ScopeId_CreatedUser",
        ["TenantRegistryId", "ScopeId", "CreatedUser"])]
    public class AskJoobyMemory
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
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [Key(2)]
        public byte ScopeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string CreatedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [Key(4)]
        public string Content { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? StatusId { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? ExpiresAt { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [Key(8)]
        public byte KindId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? AskJoobyConversationId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, SkipOnEntityFetch = true, Order = 6)]
        [ColumnType("vector(1024)")]
        [Nullable]
        [IgnoreMember]
        public string Embedding { get; set; }
    }
}