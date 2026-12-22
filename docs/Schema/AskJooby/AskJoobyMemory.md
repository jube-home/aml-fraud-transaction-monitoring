---
layout: default
title: AskJoobyMemory
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyMemory

The Salt Lick: durable memories the assistant or a user has laid down, each with a scope, a kind and an embedding so it can be recalled semantically. A memory scoped to a user is only ever recalled for that user; a system memory is recalled for everyone in the tenant.

The AskJoobyMemory table is in the Ask Jooby area of the database schema and has 11 columns.

Dynamic SQL may read the AskJoobyMemory table.

## AskJoobyMemory columns

```sql
CREATE TABLE "AskJoobyMemory" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "ScopeId" smallint NOT NULL,
    "CreatedUser" character varying(255),
    "Content" text NOT NULL,
    "Embedding" vector(1024),
    "CreatedDate" timestamp without time zone,
    "StatusId" smallint,
    "ExpiresAt" timestamp without time zone,
    "KindId" smallint DEFAULT (1) NOT NULL,
    "AskJoobyConversationId" integer,
    CONSTRAINT "PK_AskJoobyMemory" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyMemory_AskJoobyConversationId_AskJoobyConversation_I" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id"),
    CONSTRAINT "FK_AskJoobyMemory_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyMemory" IS 'The Salt Lick: durable memories the assistant or a user has laid down, each with a scope, a kind and an embedding so it can be recalled semantically. A memory scoped to a user is only ever recalled for that user; a system memory is recalled for everyone in the tenant.';
```

## AskJoobyMemory indexes

```sql
CREATE INDEX "IX_AskJoobyMemory_AskJoobyConversationId" ON "AskJoobyMemory" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyMemory_Content_Tsv" ON "AskJoobyMemory" USING gin ((to_tsvector('english', "Content")));
CREATE INDEX "IX_AskJoobyMemory_Embedding_Hnsw" ON "AskJoobyMemory" USING hnsw ("Embedding" vector_cosine_ops) WHERE "Embedding" IS NOT NULL;
CREATE INDEX "IX_AskJoobyMemory_ExpiresAt" ON "AskJoobyMemory" USING btree ("ExpiresAt");
CREATE INDEX "IX_AskJoobyMemory_TenantRegistryId_ScopeId_CreatedUser" ON "AskJoobyMemory" USING btree ("TenantRegistryId", "ScopeId", "CreatedUser");
```

## AskJoobyMemory relationships

The AskJoobyMemory table joins to these tables:

```text
"AskJoobyMemory"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMemory"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyMemory table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyMemory {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyConversationId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyMemory }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyMemory }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyMemory code

The AskJoobyMemory table is mapped by the class `Jube.Data.Poco.AskJoobyMemory` in `Jube.Data/Poco/AskJoobyMemory.cs`.
