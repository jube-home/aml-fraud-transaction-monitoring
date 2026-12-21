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
        "The retrieval corpus: documentation and source chunked for search, each chunk carrying its origin file and line range, its qualified name, its text and its embedding. Searched by combined full text and vector similarity.")]
    [PrimaryKeyConstraint("PK_AskJoobyRagChunk")]
    [TableIndex("IX_AskJoobyRagChunk_CategoryId_KindId", ["CategoryId", "KindId"])]
    [TableIndex("IX_AskJoobyRagChunk_Content_Tsv", ["(to_tsvector('english', \"Content\"))"], Method = "gin")]
    [TableIndex("IX_AskJoobyRagChunk_Embedding_Hnsw", ["Embedding halfvec_cosine_ops"], Method = "hnsw",
        Predicate = "\"Embedding\" IS NOT NULL")]
    [TableIndex("IX_AskJoobyRagChunk_Hash", ["Hash"], Unique = true)]
    [TableIndex("IX_AskJoobyRagChunk_ParentHash", ["ParentHash"])]
    [TableIndex("IX_AskJoobyRagChunk_RagHashId", ["RagHashId"])]
    [TableIndex("IX_AskJoobyRagChunk_RoutingDomainId", ["RoutingDomainId"],
        Predicate = "\"RoutingDomainId\" IS NOT NULL AND \"Deleted\" = 0")]
    [ForeignKeyConstraint("FK_AskJoobyRagChunk_RagHashId_RagHash_Id", ["RagHashId"], "RagHash", ["Id"])]
    public class AskJoobyRagChunk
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
        [ColumnType("character varying(64)")]
        [NotNull]
        [Key(1)]
        public string Hash { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(2)]
        public string ParentHash { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(3)]
        public byte? CategoryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(4)]
        public byte? KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(5)]
        public string SourceFile { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? StartLine { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? EndLine { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(8)]
        public string QualifiedName { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string Content { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the chunk is in the corpus, 1 once the RAG corpus sync job found its hash in no corpus file and logically deleted it, clearing its vector. The application database role has no DELETE grant. A chunk that returns in a later corpus is revived by setting this back to 0. Every read filters on Deleted = 0.")]
        [Key(11)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the chunk was logically deleted. Null while it is live and after it is revived.")]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The process that logically deleted the chunk, the RAG corpus sync job. Null while it is live and after it is revived.")]
        [Key(13)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (RagChunkIds.RoutingDomains), the Ask Jooby routing domain the chunk's source belongs to, worked out from its path when the corpus is built: 1 model-admin, 2 model-risk, 3 model-support, 4 case-analyst, 5 case-workflow-admin, 6 data-analyst, 7 access-admin, 8 platform-ops, 9 calculation-desk, 10 assistant-admin, 11 researcher. Null for shared code the path does not place. Search runs a third meaning-based retriever over the chunks of the searching agent's domain and fuses it with the other two, so the domain raises a chunk's rank without filtering anything out.")]
        [Key(14)]
        public byte? RoutingDomainId { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [ColumnComment(
            "Where in its source the chunk sits, as the chunker sees it: the heading path of a document section or the namespace of code. Null when the chunk has none. For reporting and debugging.")]
        [Key(15)]
        public string SourceRoute { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "The SHA-256 of the source file, as 64 lower case hexadecimal characters, at the build that produced the corpus file this chunk was last loaded from. Every chunk of one source shares it, so it tells which version of the source a chunk came from and shows rows whose source has changed since.")]
        [Key(16)]
        public string SourceHash { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The RAG corpus sync run (RagHash) that last inserted, updated, embedded or logically deleted the chunk.")]
        [Key(17)]
        public int? RagHashId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, SkipOnEntityFetch = true, Order = 11)]
        [ColumnType("halfvec(1024)")]
        [Nullable]
        [ColumnComment(
            "The chunk's vector from the embedding engine, 1024 dimensions at half precision, the precision the corpus files store it in. Null while the chunk has no vector, when it is not searched by meaning, and once it is logically deleted. Searched by cosine distance through the HNSW index.")]
        [IgnoreMember]
        public string Embedding { get; set; }
    }
}