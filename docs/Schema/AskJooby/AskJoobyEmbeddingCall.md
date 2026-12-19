---
layout: default
title: AskJoobyEmbeddingCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyEmbeddingCall

The AskJoobyEmbeddingCall table has no description on its mapped class.

The AskJoobyEmbeddingCall table is in the Ask Jooby area of the database schema and has 6 columns.

Dynamic SQL may read the AskJoobyEmbeddingCall table.

## AskJoobyEmbeddingCall columns

```sql
CREATE TABLE "AskJoobyEmbeddingCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "ModelTypeId" smallint,
    -- See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown, 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.
    "InputTokens" integer,
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyEmbeddingCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyEmbeddingCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
```

## AskJoobyEmbeddingCall indexes

```sql
CREATE INDEX "IX_AskJoobyEmbeddingCall_AskJoobyRunId" ON "AskJoobyEmbeddingCall" USING btree ("AskJoobyRunId");
```

## AskJoobyEmbeddingCall relationships

The AskJoobyEmbeddingCall table joins to these tables:

```text
"AskJoobyEmbeddingCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyEmbeddingCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyEmbeddingCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyEmbeddingCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyEmbeddingCall code

The AskJoobyEmbeddingCall table is mapped by the class `Jube.Data.Poco.AskJoobyEmbeddingCall` in `Jube.Data/Poco/AskJoobyEmbeddingCall.cs`.
