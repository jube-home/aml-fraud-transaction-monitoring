---
layout: default
title: AskJoobyToolCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyToolCall

One tool invocation within a run, with the arguments it was given, what it returned, and how long it took.

The AskJoobyToolCall table is in the Ask Jooby area of the database schema and has 8 columns.

Dynamic SQL may read the AskJoobyToolCall table.

## AskJoobyToolCall columns

```sql
CREATE TABLE "AskJoobyToolCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "ToolName" character varying(255),
    "Arguments" jsonb,
    "Result" text,
    "StatusId" smallint,
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyToolCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyToolCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyToolCall" IS 'One tool invocation within a run, with the arguments it was given, what it returned, and how long it took.';
```

## AskJoobyToolCall indexes

```sql
CREATE INDEX "IX_AskJoobyToolCall_AskJoobyRunId" ON "AskJoobyToolCall" USING btree ("AskJoobyRunId");
```

## AskJoobyToolCall relationships

The AskJoobyToolCall table joins to these tables:

```text
"AskJoobyToolCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyToolCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRun {
        int Id PK
    }
    AskJoobyToolCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyToolCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyToolCall code

The AskJoobyToolCall table is mapped by the class `Jube.Data.Poco.AskJoobyToolCall` in `Jube.Data/Poco/AskJoobyToolCall.cs`.
