---
layout: default
title: AskJoobyCompaction
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyCompaction

The record of a conversation being compacted: what the compacted span said before and after, how many messages and characters it covered, how long it took, and the embedding that makes the original text searchable afterwards. This is what lets compaction be aggressive, because nothing summarised away is actually lost.

The AskJoobyCompaction table is in the Ask Jooby area of the database schema and has 15 columns.

Dynamic SQL may read the AskJoobyCompaction table.

## AskJoobyCompaction columns

```sql
CREATE TABLE "AskJoobyCompaction" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer,
    "AskJoobyConversationId" integer,
    "AskJoobyMessageId" integer,
    "CompactedToAskJoobyMessageId" integer,
    "MessageCount" integer,
    "BeforeCharacters" integer,
    "AfterCharacters" integer,
    "Before" text,
    "After" text,
    "DurationMs" bigint,
    "CreatedUser" character varying(255),
    "CreatedDate" timestamp without time zone,
    "Embedding" vector(1024),
    CONSTRAINT "PK_AskJoobyCompaction" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyCompaction_AskJoobyConversationId_AskJoobyConversati" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id"),
    CONSTRAINT "FK_AskJoobyCompaction_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyCompaction" IS 'The record of a conversation being compacted: what the compacted span said before and after, how many messages and characters it covered, how long it took, and the embedding that makes the original text searchable afterwards. This is what lets compaction be aggressive, because nothing summarised away is actually lost.';
```

## AskJoobyCompaction indexes

```sql
CREATE INDEX "IX_AskJoobyCompaction_AskJoobyConversationId" ON "AskJoobyCompaction" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyCompaction_Before_Tsv" ON "AskJoobyCompaction" USING gin ((to_tsvector('english', "Before")));
CREATE INDEX "IX_AskJoobyCompaction_Embedding_Hnsw" ON "AskJoobyCompaction" USING hnsw ("Embedding" vector_cosine_ops) WHERE "Embedding" IS NOT NULL;
CREATE UNIQUE INDEX "IX_AskJoobyCompaction_Guid" ON "AskJoobyCompaction" USING btree ("Guid");
CREATE INDEX "IX_AskJoobyCompaction_TenantRegistryId" ON "AskJoobyCompaction" USING btree ("TenantRegistryId");
```

## AskJoobyCompaction relationships

The AskJoobyCompaction table joins to these tables:

```text
"AskJoobyCompaction"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyCompaction"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
"AskJoobyCompaction"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyCompaction table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyCompaction {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyConversationId FK
        int AskJoobyMessageId
    }
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyMessage {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyCompaction }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyCompaction }o..o| AskJoobyMessage : "AskJoobyMessageId = Id, by name"
    AskJoobyCompaction }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyCompaction code

The AskJoobyCompaction table is mapped by the class `Jube.Data.Poco.AskJoobyCompaction` in `Jube.Data/Poco/AskJoobyCompaction.cs`.
