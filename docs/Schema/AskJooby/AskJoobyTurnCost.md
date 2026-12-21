---
layout: default
title: AskJoobyTurnCost
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyTurnCost

One durable row per completed top-level turn (AskJoobyRunId is that turn's own root run, unique here), written once at the same point the live Stats banner is computed, so cost can be reported on across turns later without re-walking the run tree. Every count and cost figure here is the same figure the banner showed at the time -- a null cost means a rate was missing for something this turn used, not that it was free.

The AskJoobyTurnCost table is in the Ask Jooby area of the database schema and has 14 columns.

Dynamic SQL may read the AskJoobyTurnCost table.

## AskJoobyTurnCost columns

```sql
CREATE TABLE "AskJoobyTurnCost" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "InputTokens" integer,
    "CachedInputTokens" integer,
    "OutputTokens" integer,
    "EmbeddingInputTokens" integer,
    "RerankDocumentsCompared" integer,
    "JoobrikCount" integer,
    "DistinctJoobrikCount" integer,
    "ChatCost" double precision,
    "EmbeddingCost" double precision,
    "RerankCost" double precision,
    "TotalCost" double precision,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyTurnCost" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyTurnCost_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyTurnCost" IS 'One durable row per completed top-level turn (AskJoobyRunId is that turn''s own root run, unique here), written once at the same point the live Stats banner is computed, so cost can be reported on across turns later without re-walking the run tree. Every count and cost figure here is the same figure the banner showed at the time -- a null cost means a rate was missing for something this turn used, not that it was free.';
```

## AskJoobyTurnCost indexes

```sql
CREATE UNIQUE INDEX "IX_AskJoobyTurnCost_AskJoobyRunId" ON "AskJoobyTurnCost" USING btree ("AskJoobyRunId");
```

## AskJoobyTurnCost relationships

The AskJoobyTurnCost table joins to these tables:

```text
"AskJoobyTurnCost"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, one to zero or one)
```

The diagram of the AskJoobyTurnCost table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRun {
        int Id PK
    }
    AskJoobyTurnCost {
        int Id PK
        int AskJoobyRunId FK, UK
    }
    AskJoobyTurnCost |o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyTurnCost code

The AskJoobyTurnCost table is mapped by the class `Jube.Data.Poco.AskJoobyTurnCost` in `Jube.Data/Poco/AskJoobyTurnCost.cs`.
