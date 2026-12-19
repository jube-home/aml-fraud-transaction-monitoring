---
layout: default
title: AskJoobyRerankCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyRerankCall

The AskJoobyRerankCall table has no description on its mapped class.

The AskJoobyRerankCall table is in the Ask Jooby area of the database schema and has 7 columns.

Dynamic SQL may read the AskJoobyRerankCall table.

## AskJoobyRerankCall columns

```sql
CREATE TABLE "AskJoobyRerankCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "ModelTypeId" smallint,
    -- See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown, 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.
    "DocumentsCompared" integer,
    "TokensCompared" integer,
    -- Set only when the reranker's own response reports a token usage figure (see BgeReranker's usage parsing) -- a provider billed per document, such as a self-hosted cross encoder with no usage field, leaves this NULL and DocumentsCompared is the figure to price against instead. See AskJoobyRerankFee.
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyRerankCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyRerankCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
```

## AskJoobyRerankCall indexes

```sql
CREATE INDEX "IX_AskJoobyRerankCall_AskJoobyRunId" ON "AskJoobyRerankCall" USING btree ("AskJoobyRunId");
```

## AskJoobyRerankCall relationships

The AskJoobyRerankCall table joins to these tables:

```text
"AskJoobyRerankCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyRerankCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRerankCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyRerankCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyRerankCall code

The AskJoobyRerankCall table is mapped by the class `Jube.Data.Poco.AskJoobyRerankCall` in `Jube.Data/Poco/AskJoobyRerankCall.cs`.
