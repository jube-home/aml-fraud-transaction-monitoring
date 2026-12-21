---
layout: default
title: AskJoobyWebSearchCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyWebSearchCall

One SearchWeb tool call made against the configured web search provider (see IWebSearchClient, EnableWebSearch) -- Query is exactly what was sent, ResponseJson is the provider's own response verbatim, kept for audit and for replaying what the caller actually saw without a second live call against a result that may since have changed on the open web. Distinct from AskJoobyToolCall, which already logs every tool call's formatted text result generically: this table exists specifically so the raw provider payload survives AgentGuard screening and the tool's own prose summary, neither of which is the verbatim response.

The AskJoobyWebSearchCall table is in the Ask Jooby area of the database schema and has 6 columns.

Dynamic SQL may read the AskJoobyWebSearchCall table.

## AskJoobyWebSearchCall columns

```sql
CREATE TABLE "AskJoobyWebSearchCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "Query" text,
    -- The search string exactly as sent to the provider, after AgentGuard's own tool-call and input-injection screening has already run against it -- see WebSearchTool.SearchWeb and ToolCallAndResultGuardChatClient.
    "ResponseJson" jsonb,
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyWebSearchCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyWebSearchCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyWebSearchCall" IS 'One SearchWeb tool call made against the configured web search provider (see IWebSearchClient, EnableWebSearch) -- Query is exactly what was sent, ResponseJson is the provider''s own response verbatim, kept for audit and for replaying what the caller actually saw without a second live call against a result that may since have changed on the open web. Distinct from AskJoobyToolCall, which already logs every tool call''s formatted text result generically: this table exists specifically so the raw provider payload survives AgentGuard screening and the tool''s own prose summary, neither of which is the verbatim response.';
```

## AskJoobyWebSearchCall indexes

```sql
CREATE INDEX "IX_AskJoobyWebSearchCall_AskJoobyRunId" ON "AskJoobyWebSearchCall" USING btree ("AskJoobyRunId");
```

## AskJoobyWebSearchCall relationships

The AskJoobyWebSearchCall table joins to these tables:

```text
"AskJoobyWebSearchCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyWebSearchCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRun {
        int Id PK
    }
    AskJoobyWebSearchCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyWebSearchCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyWebSearchCall code

The AskJoobyWebSearchCall table is mapped by the class `Jube.Data.Poco.AskJoobyWebSearchCall` in `Jube.Data/Poco/AskJoobyWebSearchCall.cs`.
