---
layout: default
title: ProcessInstance
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessInstance

One process Jube started on the process engine, for a business key such as a case id. StateId is 1 running, 2 completed, 3 terminated, 4 cancelled. The columns from CurrentStepKey to MirroredDate are a searchable copy of what the engine knows, refreshed about every 30 seconds while the instance runs, so it can be filtered and sorted without asking the engine; they can lag the engine by that long.

The ProcessInstance table is in the Process area of the database schema and has 29 columns.

Dynamic SQL may not read the ProcessInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessInstance columns

ProcessInstance: columns 1 to 15 of 29.

```sql
CREATE TABLE "ProcessInstance" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "DefinitionKey" character varying(64) NOT NULL,
    -- The BPMN process id the instance runs.
    "DefinitionVersionId" integer NOT NULL,
    -- The approved version of the definition the instance was started on, matching ProcessDefinitionVersion.Id.
    "BusinessKey" character varying(100) NOT NULL,
    -- What the instance is about, such as a case id.
    "DedupKey" character varying(200) NOT NULL,
    -- Idempotency key for the start. Null engine instance id means the start was recorded but the engine has not yet confirmed it; a retry looks the instance up by business key before starting again.
    "EngineInstanceId" character varying(100),
    -- The id the process engine gave the instance. Null until the engine has confirmed the start.
    "StartedUser" character varying(255) NOT NULL,
    -- The user a manual start was made by, or the run-as account for a start made by a hook. Agent steps run as this user.
    "RunAsUser" character varying(255),
    -- The Jube user the service tasks of the instance run as, copied from the definition version it was started on.
    "HookId" integer,
    -- The hook that started the instance, matching ProcessHook.Id. Null for a manual start.
    "OutboxId" bigint,
    -- The outbox event that started the instance, matching ProcessOutbox.Id. Null for a manual start.
    "CreatedDate" timestamp without time zone NOT NULL,
    "StateId" smallint DEFAULT (1) NOT NULL,
    -- 1 running, 2 completed, 3 terminated by the engine, 4 cancelled by a person. Refreshed from the engine when a completion policy is checked.
    "EndedDate" timestamp without time zone
    -- When the instance was seen to have ended.
);
COMMENT ON TABLE "ProcessInstance" IS 'One process Jube started on the process engine, for a business key such as a case id. StateId is 1 running, 2 completed, 3 terminated, 4 cancelled. The columns from CurrentStepKey to MirroredDate are a searchable copy of what the engine knows, refreshed about every 30 seconds while the instance runs, so it can be filtered and sorted without asking the engine; they can lag the engine by that long.';
```

ProcessInstance: columns 16 to 29 of 29.

```sql
ALTER TABLE "ProcessInstance" ADD COLUMN "EndedUser" character varying(200);
-- Who cancelled the instance, when a person did.
ALTER TABLE "ProcessInstance" ADD COLUMN "EndedNote" character varying(2000);
-- The reason given when a person cancelled the instance.
ALTER TABLE "ProcessInstance" ADD COLUMN "CurrentStepKey" character varying(100);
-- The BPMN element id of the step the instance is at now, from the open task or the engine's open activity. Null before the first refresh.
ALTER TABLE "ProcessInstance" ADD COLUMN "CurrentStepName" character varying(200);
-- The name of the step the instance is at now, as shown to people. Falls back to the element id when the diagram gives no name.
ALTER TABLE "ProcessInstance" ADD COLUMN "WaitingOnKindId" smallint;
-- What the instance waits for: 1 a role (an unclaimed task for a candidate group), 2 a person (a claimed task), 3 a timer, 4 a message or reply, 5 nothing (the engine or a Jube step is working). Null before the first refresh.
ALTER TABLE "ProcessInstance" ADD COLUMN "WaitingOnName" character varying(200);
-- The role name for a role wait, the user name for a person wait, otherwise null.
ALTER TABLE "ProcessInstance" ADD COLUMN "WaitingSince" timestamp without time zone;
-- When the current wait began: the task created time, or the start of the open activity.
ALTER TABLE "ProcessInstance" ADD COLUMN "DueDate" timestamp without time zone;
-- When the open task falls due, from the due period on the task in the diagram. Null when the step has no due period.
ALTER TABLE "ProcessInstance" ADD COLUMN "Overdue" boolean DEFAULT (false) NOT NULL;
-- True when the open task is past its DueDate at the last refresh.
ALTER TABLE "ProcessInstance" ADD COLUMN "HasIncident" boolean DEFAULT (false) NOT NULL;
-- True when a step of the instance failed and has not been put right, taken from the step ledger at the last refresh.
ALTER TABLE "ProcessInstance" ADD COLUMN "LastChangeDate" timestamp without time zone;
-- When the instance last moved to a different step or a different wait. Falls back to CreatedDate when never changed.
ALTER TABLE "ProcessInstance" ADD COLUMN "Outcome" character varying(200);
-- The value of the process variable named outcome when the instance ended, otherwise null.
ALTER TABLE "ProcessInstance" ADD COLUMN "MirroredDate" timestamp without time zone;
-- When the searchable columns were last refreshed from the engine. Show it as the as of time of any list built on them.
ALTER TABLE "ProcessInstance" ADD COLUMN "StartedVia" character varying(50);
-- How the instance was started: ui, api or ask-jooby by a person, or activation-rule when an Activation Rule match started it. Null for a start made by a hook, a binding or a demonstration seed.
```

ProcessInstance: constraints.

```sql
ALTER TABLE "ProcessInstance" ADD CONSTRAINT "PK_ProcessInstance" PRIMARY KEY ("Id");
ALTER TABLE "ProcessInstance" ADD CONSTRAINT "FK_ProcessInstance_DefinitionVersionId_ProcessDefinitionVersion" FOREIGN KEY ("DefinitionVersionId") REFERENCES "ProcessDefinitionVersion" ("Id");
```

## ProcessInstance indexes

```sql
CREATE INDEX "IX_ProcessInstance_CreatedDate" ON "ProcessInstance" USING btree ("CreatedDate");
CREATE INDEX "IX_ProcessInstance_DefinitionVersionId" ON "ProcessInstance" USING btree ("DefinitionVersionId");
CREATE INDEX "IX_ProcessInstance_EndedDate_Ended" ON "ProcessInstance" USING btree ("EndedDate") WHERE "EndedDate" IS NOT NULL;
CREATE INDEX "IX_ProcessInstance_HookId" ON "ProcessInstance" USING btree ("HookId");
CREATE INDEX "IX_ProcessInstance_Running" ON "ProcessInstance" USING btree ("TenantRegistryId", "BusinessKey", "StateId");
CREATE INDEX "IX_ProcessInstance_TenantRegistryId_BusinessKey" ON "ProcessInstance" USING btree ("TenantRegistryId", "BusinessKey");
CREATE INDEX "IX_ProcessInstance_Tenant_State_DefinitionKey" ON "ProcessInstance" USING btree ("TenantRegistryId", "StateId", "DefinitionKey");
CREATE UNIQUE INDEX "UX_ProcessInstance_Tenant_DedupKey" ON "ProcessInstance" USING btree ("TenantRegistryId", "DedupKey");
```

## ProcessInstance relationships

The ProcessInstance table joins to these tables:

```text
"ProcessInstance"."DefinitionVersionId" = "ProcessDefinitionVersion"."Id" (declared, many to one, "ProcessInstance" not readable by dynamic SQL, "ProcessDefinitionVersion" not readable by dynamic SQL)
"ProcessInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessInstance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the ProcessInstance table:

```text
"AskJoobyRun"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessInstance" not readable by dynamic SQL)
"CaseDecisionRequest"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "CaseDecisionRequest" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"ProcessDecisionLog"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
```

The diagram of the ProcessInstance table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyRun {
        bigint ProcessInstanceId
    }
    CaseDecisionRequest["CaseDecisionRequest (not readable by dynamic SQL)"] {
        bigint ProcessInstanceId
    }
    ProcessDecisionLog["ProcessDecisionLog (not readable by dynamic SQL)"] {
        bigint ProcessInstanceId
    }
    ProcessDefinitionVersion["ProcessDefinitionVersion (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int DefinitionVersionId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyRun }o..o| ProcessInstance : "ProcessInstanceId = Id, by name, not readable by dynamic SQL"
    CaseDecisionRequest }o..o| ProcessInstance : "ProcessInstanceId = Id, by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..o| ProcessInstance : "ProcessInstanceId = Id, by name, not readable by dynamic SQL"
    ProcessInstance }o--|| ProcessDefinitionVersion : "DefinitionVersionId = Id, declared, not readable by dynamic SQL"
    ProcessInstance }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseDecisionRequest", "ProcessDecisionLog", "ProcessDefinitionVersion", "ProcessInstance", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessInstance code

The ProcessInstance table is mapped by the class `Jube.Data.Poco.ProcessInstance` in `Jube.Data/Poco/ProcessInstance.cs`.
