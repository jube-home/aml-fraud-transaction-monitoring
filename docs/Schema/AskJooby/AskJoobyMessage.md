---
layout: default
title: AskJoobyMessage
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyMessage

One message in a conversation, with its role, its content and an embedding for semantic search. A row marked IsCompact is a compaction summary standing in for the span of messages up to CompactedToAskJoobyMessageId rather than something anybody said.

The AskJoobyMessage table is in the Ask Jooby area of the database schema and has 13 columns.

Dynamic SQL may read the AskJoobyMessage table.

## AskJoobyMessage columns

```sql
CREATE TABLE "AskJoobyMessage" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "RoleId" smallint,
    "Content" text,
    "CreatedDate" timestamp without time zone,
    "EntryTypeId" smallint DEFAULT (1) NOT NULL,
    "AskJoobyRunId" integer,
    "Embedding" vector(1024),
    "IsCompact" boolean,
    "IsNudge" boolean,
    -- True when this User message was sent while Jooby was already replying to this conversation -- persisted exactly like any other message. NULL for every other message.
    "CompactedToAskJoobyMessageId" integer,
    "IconId" integer,
    -- The AgentToolIcon id of the icon drawn beside a Step pill for the tool it narrates, for example the id of Database for RunSqlQuery. Null for every other entry kind, and for steps recorded before icons existed.
    "Detail" text,
    -- The narrated exchange (tool arguments/result or delegated sub-agent reply) that backs the expand/collapse pill for a Step, Delegation, Handoff, Validation or Revision entry, exactly as streamed live. Null for every other entry kind, and for entries recorded before this column existed.
    CONSTRAINT "PK_AskJoobyMessage" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyMessage_AskJoobyConversationId_AskJoobyConversation_" FOREIGN KEY ("AskJoobyConversationId") REFERENCES "AskJoobyConversation" ("Id")
);
COMMENT ON TABLE "AskJoobyMessage" IS 'One message in a conversation, with its role, its content and an embedding for semantic search. A row marked IsCompact is a compaction summary standing in for the span of messages up to CompactedToAskJoobyMessageId rather than something anybody said.';
```

## AskJoobyMessage indexes

```sql
CREATE INDEX "IX_AskJoobyMessage_AskJoobyConversationId" ON "AskJoobyMessage" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyMessage_AskJoobyRunId" ON "AskJoobyMessage" USING btree ("AskJoobyRunId");
CREATE INDEX "IX_AskJoobyMessage_Content_Trgm" ON "AskJoobyMessage" USING gin ((lower("Content")) gin_trgm_ops);
CREATE INDEX "IX_AskJoobyMessage_Content_Tsv" ON "AskJoobyMessage" USING gin ((to_tsvector('english', "Content")));
CREATE INDEX "IX_AskJoobyMessage_CreatedDate" ON "AskJoobyMessage" USING btree ("CreatedDate");
CREATE INDEX "IX_AskJoobyMessage_Embedding_Hnsw" ON "AskJoobyMessage" USING hnsw ("Embedding" vector_cosine_ops) WHERE "Embedding" IS NOT NULL;
CREATE INDEX "IX_AskJoobyMessage_EntryTypeId" ON "AskJoobyMessage" USING btree ("EntryTypeId");
CREATE INDEX "IX_AskJoobyMessage_IsCompact" ON "AskJoobyMessage" USING btree ("IsCompact");
```

## AskJoobyMessage relationships

The AskJoobyMessage table joins to these tables:

```text
"AskJoobyMessage"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (declared, many to zero or one)
"AskJoobyMessage"."AskJoobyRunId" = "AskJoobyRun"."Id" (by name, many to zero or one)
```

These tables join to the AskJoobyMessage table:

```text
"AskJoobyCompaction"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
"AskJoobyFile"."AskJoobyMessageId" = "AskJoobyMessage"."Id" (by name, many to zero or one)
```

The diagram of the AskJoobyMessage table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyCompaction {
        int AskJoobyMessageId
    }
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyFile {
        int AskJoobyMessageId
    }
    AskJoobyMessage {
        int Id PK
        int AskJoobyConversationId FK
        int AskJoobyRunId
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyCompaction }o..o| AskJoobyMessage : "AskJoobyMessageId = Id, by name"
    AskJoobyFile }o..o| AskJoobyMessage : "AskJoobyMessageId = Id, by name"
    AskJoobyMessage }o--o| AskJoobyConversation : "AskJoobyConversationId = Id, declared"
    AskJoobyMessage }o..o| AskJoobyRun : "AskJoobyRunId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyMessage code

The AskJoobyMessage table is mapped by the class `Jube.Data.Poco.AskJoobyMessage` in `Jube.Data/Poco/AskJoobyMessage.cs`.
