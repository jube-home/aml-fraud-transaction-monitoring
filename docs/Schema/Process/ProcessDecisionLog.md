---
layout: default
title: ProcessDecisionLog
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessDecisionLog

The record of every decision table evaluation made for a case, kept by Jube so that the engine does not have to keep it. Jube writes one row for each evaluation, a decision task inside a process or a standalone evaluation, with the inputs, the outputs and the rules that matched, and then deletes the engine's own history of the evaluation, because the engine history carries case values and cannot be found by case when a data subject asks for erasure. Erasing a case deletes its rows. Tenant scoped; read on the case page by anyone who can see the case.

The ProcessDecisionLog table is in the Process area of the database schema and has 23 columns.

Dynamic SQL may not read the ProcessDecisionLog table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessDecisionLog columns

```sql
CREATE TABLE "ProcessDecisionLog" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "CaseId" integer,
    -- The case the evaluation was about, taken from the business key of the process instance or supplied by the caller of a standalone evaluation. Empty only when the evaluation could not be tied to a case.
    "CaseKeyValue" character varying(400),
    -- The key value of the case when the row was written, so that an erasure of the subject finds the row even when the case row itself is gone.
    "ProcessInstanceId" bigint,
    -- The Jube process instance that made the evaluation. Empty for a standalone evaluation.
    "EngineInstanceId" character varying(64),
    -- The engine's own id of that process instance. Empty for a standalone evaluation.
    "StepKey" character varying(100),
    -- The id of the decision task in the diagram that made the evaluation. Empty for a standalone evaluation.
    "DecisionKey" character varying(100) NOT NULL,
    -- The key of the decision definition that was evaluated.
    "DefinitionVersion" integer NOT NULL,
    -- The version of the decision definition at the time of the evaluation, as the engine numbered it.
    "InputsJson" jsonb NOT NULL,
    -- The inputs of the evaluation as a json array of clause name, type and value.
    "OutputsJson" jsonb NOT NULL,
    -- The outputs of the evaluation as a json array of rule id, variable name, type and value.
    "MatchedRuleIdsJson" jsonb NOT NULL,
    -- The ids of the rules of the decision table that matched, as a json array of text.
    "EvaluatedUser" character varying(255),
    -- The user the process ran as when the decision was evaluated.
    "EvaluatedDate" timestamp without time zone NOT NULL,
    -- When the engine evaluated the decision, in UTC.
    "EngineDecisionInstanceId" character varying(64),
    -- The id of the engine's history record of this evaluation, which Jube deletes once the row is written. Also the key that stops one evaluation being recorded twice. Empty for a standalone evaluation that Jube made itself, because the engine does not return the id.
    "EngineDeletedDate" timestamp without time zone,
    -- When the engine's history record was deleted. Empty while the deletion is outstanding, which the process status page reports as a problem to act on.
    "EngineDeleteAttempts" integer DEFAULT (0) NOT NULL,
    -- How many times the deletion of the engine's history record has been tried.
    "EngineDeleteReason" character varying(64),
    -- Why the last attempt to delete the engine's history record failed, as a short code; never error text.
    "EngineDeleteLastAttemptDate" timestamp without time zone,
    -- When the deletion of the engine's history record was last tried, in UTC, which the back-off between attempts is measured from.
    "CreatedDate" timestamp without time zone NOT NULL,
    "Deleted" smallint,
    -- 1 when the row has been logically deleted; Jube never physically deletes it. Every query filters it. Only the erasure of a data subject, running as the purge role, removes rows physically.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" character varying(255),
    CONSTRAINT "PK_ProcessDecisionLog" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessDecisionLog" IS 'The record of every decision table evaluation made for a case, kept by Jube so that the engine does not have to keep it. Jube writes one row for each evaluation, a decision task inside a process or a standalone evaluation, with the inputs, the outputs and the rules that matched, and then deletes the engine''s own history of the evaluation, because the engine history carries case values and cannot be found by case when a data subject asks for erasure. Erasing a case deletes its rows. Tenant scoped; read on the case page by anyone who can see the case.';
```

## ProcessDecisionLog indexes

```sql
CREATE INDEX "IX_ProcessDecisionLog_CreatedDate" ON "ProcessDecisionLog" USING btree ("CreatedDate");
CREATE INDEX "IX_ProcessDecisionLog_EngineHistoryPending" ON "ProcessDecisionLog" USING btree ("Id") WHERE "EngineDecisionInstanceId" IS NOT NULL AND "EngineDeletedDate" IS NULL;
CREATE INDEX "IX_ProcessDecisionLog_Tenant_Case" ON "ProcessDecisionLog" USING btree ("TenantRegistryId", "CaseId", "Id" DESC);
CREATE INDEX "IX_ProcessDecisionLog_Tenant_Instance" ON "ProcessDecisionLog" USING btree ("TenantRegistryId", "ProcessInstanceId");
CREATE UNIQUE INDEX "UX_ProcessDecisionLog_Tenant_EngineDecisionInstance" ON "ProcessDecisionLog" USING btree ("TenantRegistryId", "EngineDecisionInstanceId") WHERE "EngineDecisionInstanceId" IS NOT NULL;
```

## ProcessDecisionLog relationships

The ProcessDecisionLog table joins to these tables:

```text
"ProcessDecisionLog"."CaseId" = "Case"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL)
"ProcessDecisionLog"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"ProcessDecisionLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDecisionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessDecisionLog table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    ProcessDecisionLog["ProcessDecisionLog (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
        bigint ProcessInstanceId
    }
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessDecisionLog }o..o| Case : "CaseId = Id, by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..o| ProcessInstance : "ProcessInstanceId = Id, by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessDecisionLog", "ProcessInstance", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessDecisionLog code

The ProcessDecisionLog table is mapped by the class `Jube.Data.Poco.ProcessDecisionLog` in `Jube.Data/Poco/ProcessDecisionLog.cs`.
