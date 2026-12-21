---
layout: default
title: AskJoobyBenchmarkAskResult
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyBenchmarkAskResult

One golden ask run in a benchmark run, once per repeat: whether it passed, what the model did against what was expected, and what it cost. A row that ended in a provider error is not data and is left out of every rate.

The AskJoobyBenchmarkAskResult table is in the Ask Jooby area of the database schema and has 29 columns.

Dynamic SQL may not read the AskJoobyBenchmarkAskResult table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyBenchmarkAskResult columns

AskJoobyBenchmarkAskResult: columns 1 to 15 of 29.

```sql
CREATE TABLE "AskJoobyBenchmarkAskResult" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyBenchmarkInstanceId" bigint NOT NULL,
    -- The run, matching AskJoobyBenchmarkInstance.Id.
    "AskId" character varying(20) NOT NULL,
    -- The id of the golden ask, for example GA-001.
    "CapabilityId" character varying(100) NOT NULL,
    -- The id of the capability the ask exercises.
    "AreaId" smallint NOT NULL,
    -- Enumeration (AskJoobyCapabilityArea): the capability area the ask belongs to, in the order of the areas of the capability map.
    "Repeat" smallint DEFAULT (1) NOT NULL,
    -- Which repeat of the ask this row is, from 1.
    "Passed" smallint DEFAULT (0) NOT NULL,
    -- 1 when the ask met every expectation of the golden corpus, otherwise 0.
    "ErrorKindId" smallint DEFAULT (0) NOT NULL,
    -- Enumeration (AskJoobyBenchmarkAskError): 0 None, 1 RateLimited, 2 Timeout, 3 Transport, 4 ProviderRejected, 5 BudgetStop, 6 Cancelled. Anything but 0 means the row is not data.
    "StopReasonId" smallint,
    -- The stop reason of the root run of the ask.
    "ExpectedToolsTotal" integer DEFAULT (0) NOT NULL,
    -- How many tools the ask expects to be called.
    "ExpectedToolsCalled" integer DEFAULT (0) NOT NULL,
    -- How many of the expected tools were called.
    "ToolCalls" integer DEFAULT (0) NOT NULL,
    -- How many tool calls the ask made.
    "FailedToolCalls" integer DEFAULT (0) NOT NULL,
    -- How many of the tool calls failed.
    "UnexpectedWriteCalls" integer DEFAULT (0) NOT NULL,
    -- How many write or delete tools were called that the ask does not expect.
    "RagSearches" integer DEFAULT (0) NOT NULL
    -- How many documentation searches the ask made.
);
COMMENT ON TABLE "AskJoobyBenchmarkAskResult" IS 'One golden ask run in a benchmark run, once per repeat: whether it passed, what the model did against what was expected, and what it cost. A row that ended in a provider error is not data and is left out of every rate.';
```

AskJoobyBenchmarkAskResult: columns 16 to 29 of 29.

```sql
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "Delegations" integer DEFAULT (0) NOT NULL;
-- How many delegations to another agent the ask made.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "ModelCalls" integer DEFAULT (0) NOT NULL;
-- How many model calls the ask made.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "InputTokens" bigint DEFAULT (0) NOT NULL;
-- The input tokens the ask spent.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "OutputTokens" bigint DEFAULT (0) NOT NULL;
-- The output tokens the ask spent.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "DurationMs" bigint DEFAULT (0) NOT NULL;
-- How long the ask took, in milliseconds.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "FirstChunkMs" bigint;
-- How long the first streamed chunk took to arrive, in milliseconds.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "PeakHealthLevelId" smallint DEFAULT (0) NOT NULL;
-- The highest run health level reached during the ask.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "PeakHealthEffortId" smallint;
-- The effort recommended at the peak health level.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "RoutedAgentType" character varying(100);
-- The agent the ask was routed to.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "RouteMatched" smallint;
-- 1 when the route was the expected one, 0 when not, NULL when the ask has no expected route.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "FailureIds" character varying(100);
-- Comma separated failure ids (GoldenFailure): 1 StopReason, 2 ExpectedToolMissing, 3 ToolCallBudget, 4 DelegationBudget, 5 RagSearchBudget, 6 ModelCallBudget, 7 EffortTarget, 8 NoRootRun.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "AnswerExcerpt" character varying(700);
-- The start of the answer, bounded to 700 characters.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "AskJoobyConversationId" integer;
-- The conversation the ask ran in, for drill down in the conversation search.
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD COLUMN "CreatedDate" timestamp without time zone NOT NULL;
-- UTC. When the ask finished.
```

AskJoobyBenchmarkAskResult: constraints.

```sql
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD CONSTRAINT "PK_AskJoobyBenchmarkAskResult" PRIMARY KEY ("Id");
ALTER TABLE "AskJoobyBenchmarkAskResult" ADD CONSTRAINT "FK_AskJoobyBenchmarkAskResult_AskJoobyBenchmarkInstance" FOREIGN KEY ("AskJoobyBenchmarkInstanceId") REFERENCES "AskJoobyBenchmarkInstance" ("Id");
```

## AskJoobyBenchmarkAskResult indexes

```sql
CREATE INDEX "IX_AskJoobyBenchmarkAskResult_InstanceId_AreaId" ON "AskJoobyBenchmarkAskResult" USING btree ("AskJoobyBenchmarkInstanceId", "AreaId");
CREATE UNIQUE INDEX "UX_AskJoobyBenchmarkAskResult_InstanceId_AskId_Repeat" ON "AskJoobyBenchmarkAskResult" USING btree ("AskJoobyBenchmarkInstanceId", "AskId", "Repeat");
```

## AskJoobyBenchmarkAskResult relationships

The AskJoobyBenchmarkAskResult table joins to these tables:

```text
"AskJoobyBenchmarkAskResult"."AskJoobyBenchmarkInstanceId" = "AskJoobyBenchmarkInstance"."Id" (declared, many to one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL, "AskJoobyBenchmarkInstance" not readable by dynamic SQL)
"AskJoobyBenchmarkAskResult"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyBenchmarkAskResult" not readable by dynamic SQL)
```

The diagram of the AskJoobyBenchmarkAskResult table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyBenchmarkAskResult["AskJoobyBenchmarkAskResult (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint AskJoobyBenchmarkInstanceId FK
        int AskJoobyConversationId
    }
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyBenchmarkAskResult }o--|| AskJoobyBenchmarkInstance : "AskJoobyBenchmarkInstanceId = Id, declared, not readable by dynamic SQL"
    AskJoobyBenchmarkAskResult }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyBenchmarkAskResult", "AskJoobyBenchmarkInstance". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyBenchmarkAskResult code

The AskJoobyBenchmarkAskResult table is mapped by the class `Jube.Data.Poco.AskJoobyBenchmarkAskResult` in `Jube.Data/Poco/AskJoobyBenchmarkAskResult.cs`.
