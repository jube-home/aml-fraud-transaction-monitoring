---
layout: default
title: AskJoobyRagChunk
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyRagChunk

The retrieval corpus: documentation and source chunked for search, each chunk carrying its origin file and line range, its qualified name, its text and its embedding. Searched by combined full text and vector similarity.

The AskJoobyRagChunk table is in the Ask Jooby area of the database schema and has 19 columns.

Dynamic SQL may read the AskJoobyRagChunk table.

## AskJoobyRagChunk columns

```sql
CREATE TABLE "AskJoobyRagChunk" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Hash" character varying(64) NOT NULL,
    "ParentHash" character varying(64),
    "CategoryId" smallint,
    "KindId" smallint,
    "SourceFile" character varying(1024),
    "StartLine" integer,
    "EndLine" integer,
    "QualifiedName" character varying(1024),
    "Content" text,
    "Embedding" halfvec(1024),
    -- The chunk's vector from the embedding engine, 1024 dimensions at half precision, the precision the corpus files store it in. Null while the chunk has no vector, when it is not searched by meaning, and once it is logically deleted. Searched by cosine distance through the HNSW index.
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the chunk is in the corpus, 1 once the RAG corpus sync job found its hash in no corpus file and logically deleted it, clearing its vector. The application database role has no DELETE grant. A chunk that returns in a later corpus is revived by setting this back to 0. Every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the chunk was logically deleted. Null while it is live and after it is revived.
    "DeletedUser" character varying(255),
    -- The process that logically deleted the chunk, the RAG corpus sync job. Null while it is live and after it is revived.
    "RoutingDomainId" smallint,
    -- Enumeration (RagChunkIds.RoutingDomains), the Ask Jooby routing domain the chunk's source belongs to, worked out from its path when the corpus is built: 1 model-admin, 2 model-risk, 3 model-support, 4 case-analyst, 5 case-workflow-admin, 6 data-analyst, 7 access-admin, 8 platform-ops, 9 calculation-desk, 10 assistant-admin, 11 researcher. Null for shared code the path does not place. Search runs a third meaning-based retriever over the chunks of the searching agent's domain and fuses it with the other two, so the domain raises a chunk's rank without filtering anything out.
    "SourceRoute" character varying(1024),
    -- Where in its source the chunk sits, as the chunker sees it: the heading path of a document section or the namespace of code. Null when the chunk has none. For reporting and debugging.
    "SourceHash" character varying(64),
    -- The SHA-256 of the source file, as 64 lower case hexadecimal characters, at the build that produced the corpus file this chunk was last loaded from. Every chunk of one source shares it, so it tells which version of the source a chunk came from and shows rows whose source has changed since.
    "RagHashId" integer,
    -- The RAG corpus sync run (RagHash) that last inserted, updated, embedded or logically deleted the chunk.
    CONSTRAINT "PK_AskJoobyRagChunk" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyRagChunk_RagHashId_RagHash_Id" FOREIGN KEY ("RagHashId") REFERENCES "RagHash" ("Id")
);
COMMENT ON TABLE "AskJoobyRagChunk" IS 'The retrieval corpus: documentation and source chunked for search, each chunk carrying its origin file and line range, its qualified name, its text and its embedding. Searched by combined full text and vector similarity.';
```

## AskJoobyRagChunk indexes

```sql
CREATE INDEX "IX_AskJoobyRagChunk_CategoryId_KindId" ON "AskJoobyRagChunk" USING btree ("CategoryId", "KindId");
CREATE INDEX "IX_AskJoobyRagChunk_Content_Tsv" ON "AskJoobyRagChunk" USING gin ((to_tsvector('english', "Content")));
CREATE INDEX "IX_AskJoobyRagChunk_Embedding_Hnsw" ON "AskJoobyRagChunk" USING hnsw ("Embedding" halfvec_cosine_ops) WHERE "Embedding" IS NOT NULL;
CREATE UNIQUE INDEX "IX_AskJoobyRagChunk_Hash" ON "AskJoobyRagChunk" USING btree ("Hash");
CREATE INDEX "IX_AskJoobyRagChunk_ParentHash" ON "AskJoobyRagChunk" USING btree ("ParentHash");
CREATE INDEX "IX_AskJoobyRagChunk_RagHashId" ON "AskJoobyRagChunk" USING btree ("RagHashId");
CREATE INDEX "IX_AskJoobyRagChunk_RoutingDomainId" ON "AskJoobyRagChunk" USING btree ("RoutingDomainId") WHERE "RoutingDomainId" IS NOT NULL AND "Deleted" = 0;
```

## AskJoobyRagChunk relationships

The AskJoobyRagChunk table joins to these tables:

```text
"AskJoobyRagChunk"."RagHashId" = "RagHash"."Id" (declared, many to zero or one, "RagHash" not readable by dynamic SQL)
```

The diagram of the AskJoobyRagChunk table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRagChunk {
        int Id PK
        int RagHashId FK
    }
    RagHash["RagHash (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyRagChunk }o--o| RagHash : "RagHashId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RagHash". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyRagChunk code

The AskJoobyRagChunk table is mapped by the class `Jube.Data.Poco.AskJoobyRagChunk` in `Jube.Data/Poco/AskJoobyRagChunk.cs`.
