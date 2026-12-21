---
layout: default
title: CaseAgentReplayResult
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseAgentReplayResult

The model's recommendation for one closed case in a replay, beside the outcome people reached.

The CaseAgentReplayResult table is in the Cases area of the database schema and has 11 columns.

Dynamic SQL may not read the CaseAgentReplayResult table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseAgentReplayResult columns

```sql
CREATE TABLE "CaseAgentReplayResult" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ReplayGuid" uuid NOT NULL,
    -- The replay. Joins CaseAgentReplay on Guid.
    "CaseId" integer NOT NULL,
    -- The closed case.
    "HumanOutcomeId" smallint NOT NULL,
    -- Enumeration (CaseStatusOutcome) of the status the case closed in: 1 Confirmed, 2 Not confirmed.
    "RecommendedOutcomeId" smallint,
    -- Enumeration (CaseStatusOutcome) the model recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive; empty when the answer was unusable.
    "AsOfDate" timestamp without time zone NOT NULL,
    -- UTC. The cut-off of the facts shown to the model.
    "Rationale" character varying(4000),
    -- What the model wrote to explain its recommendation, word for word; empty when the answer was unusable or the replay ran before reasons were kept.
    "Evidence" character varying(4000),
    -- A JSON array of the short citations the model gave of the facts it relied on; empty when it gave none.
    "DispositionId" smallint,
    -- Enumeration (CaseAgentReplayDisposition), the finding of a person who audited this result: 1 The agent was right, 2 The analyst was right, 3 Unclear; empty until somebody has audited it.
    "DispositionUser" text,
    -- The user who last set the disposition.
    "DispositionDate" timestamp without time zone,
    -- UTC. When the disposition was last set.
    CONSTRAINT "PK_CaseAgentReplayResult" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseAgentReplayResult" IS 'The model''s recommendation for one closed case in a replay, beside the outcome people reached.';
```

## CaseAgentReplayResult indexes

```sql
CREATE UNIQUE INDEX "IX_CaseAgentReplayResult_Case" ON "CaseAgentReplayResult" USING btree ("ReplayGuid", "CaseId");
```

## CaseAgentReplayResult relationships

The CaseAgentReplayResult table joins to these tables:

```text
"CaseAgentReplayResult"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentReplayResult" not readable by dynamic SQL)
```

These tables join to the CaseAgentReplayResult table:

```text
"CaseAgentReplayResultNote"."CaseAgentReplayResultId" = "CaseAgentReplayResult"."Id" (by name, many to one, "CaseAgentReplayResultNote" not readable by dynamic SQL, "CaseAgentReplayResult" not readable by dynamic SQL)
```

The diagram of the CaseAgentReplayResult table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseAgentReplayResult["CaseAgentReplayResult (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId
    }
    CaseAgentReplayResultNote["CaseAgentReplayResultNote (not readable by dynamic SQL)"] {
        bigint CaseAgentReplayResultId
    }
    CaseAgentReplayResult }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    CaseAgentReplayResultNote }o..|| CaseAgentReplayResult : "CaseAgentReplayResultId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAgentReplayResult", "CaseAgentReplayResultNote". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseAgentReplayResult code

The CaseAgentReplayResult table is mapped by the class `Jube.Data.Poco.CaseAgentReplayResult` in `Jube.Data/Poco/CaseAgentReplayResult.cs`.
