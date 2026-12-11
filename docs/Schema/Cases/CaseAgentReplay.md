---
layout: default
title: CaseAgentReplay
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseAgentReplay

A replay of the triage prompt over closed cases: for each case the model is shown only the facts that existed shortly after the case was created, with no tools, and its recommendation is compared with the outcome people actually reached. It measures a prompt and model, not the live tool-using agent.

The CaseAgentReplay table is in the Cases area of the database schema and has 19 columns.

Dynamic SQL may not read the CaseAgentReplay table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseAgentReplay columns

```sql
CREATE TABLE "CaseAgentReplay" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant whose cases are replayed.
    "StatusId" smallint NOT NULL,
    -- Enumeration (CaseAgentReplayStatus): 1 Pending, 2 Running, 3 Completed, 4 Failed.
    "PromptText" character varying(4000),
    -- The prompt under test, or empty for the built-in replay prompt.
    "AgentDefinitionHash" character varying(64) NOT NULL,
    -- SHA-256 of the prompt used, so replays can be compared by definition.
    "ModelName" character varying(200),
    -- The model id the provider reported.
    "FromDate" timestamp without time zone NOT NULL,
    -- UTC. Cases closed at or after this instant are replayed.
    "ToDate" timestamp without time zone NOT NULL,
    -- UTC. Cases closed before this instant are replayed.
    "MaximumCases" integer NOT NULL,
    -- The most cases replayed, newest closed first.
    "AsOfMinutes" integer NOT NULL,
    -- How many minutes after a case was created the facts are cut off. Nothing later is shown to the model.
    "CaseWorkflowGuid" uuid,
    -- Only cases of this workflow, when given.
    "CasesSelected" integer DEFAULT (0) NOT NULL,
    -- How many closed cases the replay chose.
    "CasesScored" integer DEFAULT (0) NOT NULL,
    -- How many of them the model answered usably.
    "Error" character varying(500),
    -- A plain reason a failed replay failed; never database text.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "StartedDate" timestamp without time zone,
    -- When the job began the replay (UTC). Null while it is pending.
    "CompletedDate" timestamp without time zone,
    -- When the replay finished or failed (UTC). Null until then.
    CONSTRAINT "PK_CaseAgentReplay" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseAgentReplay" IS 'A replay of the triage prompt over closed cases: for each case the model is shown only the facts that existed shortly after the case was created, with no tools, and its recommendation is compared with the outcome people actually reached. It measures a prompt and model, not the live tool-using agent.';
```

## CaseAgentReplay indexes

```sql
CREATE UNIQUE INDEX "IX_CaseAgentReplay_Guid" ON "CaseAgentReplay" USING btree ("Guid");
```

## CaseAgentReplay relationships

The CaseAgentReplay table joins to these tables:

```text
"CaseAgentReplay"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseAgentReplay" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseAgentReplay table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseAgentReplay["CaseAgentReplay (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseAgentReplay }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseAgentReplay", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseAgentReplay code

The CaseAgentReplay table is mapped by the class `Jube.Data.Poco.CaseAgentReplay` in `Jube.Data/Poco/CaseAgentReplay.cs`.
