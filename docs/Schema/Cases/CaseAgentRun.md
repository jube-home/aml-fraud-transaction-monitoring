---
layout: default
title: CaseAgentRun
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseAgentRun

A recommendation made headlessly and read-only by the case triage agent for one open case. The agent only recommends; an analyst accepts it or overrides it with a reason, and nothing here closes a case.

The CaseAgentRun table is in the Cases area of the database schema and has 16 columns.

Dynamic SQL may not read the CaseAgentRun table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseAgentRun columns

```sql
CREATE TABLE "CaseAgentRun" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the case belongs to.
    "CaseId" integer NOT NULL,
    -- The case the recommendation is about.
    "RecommendedOutcomeId" smallint NOT NULL,
    -- Enumeration (CaseStatusOutcome) the agent recommends: 1 Confirmed, 2 Not confirmed, 0 inconclusive.
    "Rationale" character varying(4000) NOT NULL,
    -- The agent's reasoning in plain prose.
    "Evidence" character varying(8000),
    -- JSON array of short citations of the facts the agent relied on.
    "FactsHash" character varying(64) NOT NULL,
    -- Hash of the case facts at the time; a new run is only made when the facts change.
    "AskJoobyConversationId" integer,
    -- The AskJooby conversation that holds the agent's full working, for audit.
    "ModelName" character varying(200),
    -- The model id the provider reported for the run, kept as governance evidence.
    "AgentDefinitionHash" character varying(64) NOT NULL,
    -- SHA-256 of the triage prompt the run used, so runs can be compared by definition.
    "StateId" smallint NOT NULL,
    -- Enumeration (CaseAgentRunState): 1 Pending, 2 Accepted, 3 Overridden, 4 Superseded by a newer run.
    "OverrideReason" character varying(500),
    -- The analyst's reason for overriding the recommendation.
    "DecidedUser" text,
    -- The analyst who accepted or overrode the recommendation.
    "DecidedDate" timestamp without time zone,
    -- When the recommendation was accepted or overridden.
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_CaseAgentRun" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseAgentRun" IS 'A recommendation made headlessly and read-only by the case triage agent for one open case. The agent only recommends; an analyst accepts it or overrides it with a reason, and nothing here closes a case.';
```

## CaseAgentRun indexes

```sql
CREATE INDEX "IX_CaseAgentRun_AskJoobyConversationId" ON "CaseAgentRun" USING btree ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL;
CREATE INDEX "IX_CaseAgentRun_Case" ON "CaseAgentRun" USING btree ("CaseId", "Id" DESC);
CREATE UNIQUE INDEX "IX_CaseAgentRun_Guid" ON "CaseAgentRun" USING btree ("Guid");
```

## CaseAgentRun relationships

The CaseAgentRun table joins to these tables:

```text
"CaseAgentRun"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "CaseAgentRun" not readable by dynamic SQL)
"CaseAgentRun"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL)
"CaseAgentRun"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseAgentRun table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    Case {
        int Id PK
    }
    CaseAgentRun["CaseAgentRun (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
        int AskJoobyConversationId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseAgentRun }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name, not readable by dynamic SQL"
    CaseAgentRun }o..|| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    CaseAgentRun }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAgentRun", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseAgentRun code

The CaseAgentRun table is mapped by the class `Jube.Data.Poco.CaseAgentRun` in `Jube.Data/Poco/CaseAgentRun.cs`.
