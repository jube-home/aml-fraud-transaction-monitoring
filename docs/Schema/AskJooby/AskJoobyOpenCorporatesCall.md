---
layout: default
title: AskJoobyOpenCorporatesCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyOpenCorporatesCall

One OpenCorporatesTool call made against the configured KYB/UBO provider (see IOpenCorporatesClient, EnableOpenCorporates) -- Query is exactly what was sent (a name, a jurisdiction/company number pair, or a UBO search term), ResponseJson is the provider's own response verbatim. Distinct from AskJoobyToolCall, which already logs every tool call's formatted text result generically: this table exists specifically so the raw provider payload survives AgentGuard screening and the tool's own prose summary, neither of which is the verbatim response.

The AskJoobyOpenCorporatesCall table is in the Ask Jooby area of the database schema and has 7 columns.

Dynamic SQL may read the AskJoobyOpenCorporatesCall table.

## AskJoobyOpenCorporatesCall columns

```sql
CREATE TABLE "AskJoobyOpenCorporatesCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "Operation" character varying(255),
    -- Which of OpenCorporatesTool's three methods made this call: SearchCompany, GetCompanyDetails, or SearchBeneficialOwners.
    "Query" text,
    -- The identifying input exactly as sent to the provider, after AgentGuard's own tool-call and input-injection screening has already run against it -- see OpenCorporatesTool and ToolCallAndResultGuardChatClient.
    "ResponseJson" jsonb,
    "DurationMs" bigint,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_AskJoobyOpenCorporatesCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyOpenCorporatesCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyOpenCorporatesCall" IS 'One OpenCorporatesTool call made against the configured KYB/UBO provider (see IOpenCorporatesClient, EnableOpenCorporates) -- Query is exactly what was sent (a name, a jurisdiction/company number pair, or a UBO search term), ResponseJson is the provider''s own response verbatim. Distinct from AskJoobyToolCall, which already logs every tool call''s formatted text result generically: this table exists specifically so the raw provider payload survives AgentGuard screening and the tool''s own prose summary, neither of which is the verbatim response.';
```

## AskJoobyOpenCorporatesCall indexes

```sql
CREATE INDEX "IX_AskJoobyOpenCorporatesCall_AskJoobyRunId" ON "AskJoobyOpenCorporatesCall" USING btree ("AskJoobyRunId");
```

## AskJoobyOpenCorporatesCall relationships

The AskJoobyOpenCorporatesCall table joins to these tables:

```text
"AskJoobyOpenCorporatesCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyOpenCorporatesCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyOpenCorporatesCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyOpenCorporatesCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyOpenCorporatesCall code

The AskJoobyOpenCorporatesCall table is mapped by the class `Jube.Data.Poco.AskJoobyOpenCorporatesCall` in `Jube.Data/Poco/AskJoobyOpenCorporatesCall.cs`.
