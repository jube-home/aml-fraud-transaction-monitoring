---
layout: default
title: ProcessStepLedger
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessStepLedger

One row for each process engine external task a Jube worker has picked up, written before the step runs and finished before the engine is told. It is what makes a step run once: when the engine redelivers a task whose lock expired, the stored outcome is replayed to the engine instead of repeating the step's side effects.

The ProcessStepLedger table is in the Process area of the database schema and has 17 columns.

Dynamic SQL may not read the ProcessStepLedger table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessStepLedger columns

```sql
CREATE TABLE "ProcessStepLedger" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "ExternalTaskId" character varying(100) NOT NULL,
    -- The id the process engine gave the external task.
    "Topic" character varying(200) NOT NULL,
    -- The external task topic, which names the step the worker runs.
    "ProcessInstanceId" character varying(100) NOT NULL,
    -- The id the process engine gave the instance the task belongs to.
    "DefinitionKey" character varying(64) NOT NULL,
    -- The BPMN process id of the instance.
    "ActivityId" character varying(255),
    -- The BPMN activity id of the step in the definition.
    "BusinessKey" character varying(100),
    -- The business key of the instance, such as the case id.
    "StatusId" smallint NOT NULL,
    -- 1 running, 2 completed, 3 ended with a modelled BPMN error, 4 failed and may be retried. A task found still running when it is redelivered has an unknown outcome and is failed for a person to decide.
    "Attempts" integer NOT NULL,
    -- How many times the task has been delivered to a worker.
    "ResultJson" text,
    -- JSON object of the variables the step returned to the process, before they were prefixed with the activity id.
    "ErrorCode" character varying(64),
    -- The BPMN error code raised, or a short failure code; never error text from the engine or the database.
    "Message" character varying(500),
    -- A short account of the outcome, for a person reading the ledger.
    "WorkerId" character varying(100),
    -- The worker that picked the task up.
    "StartedDate" timestamp without time zone NOT NULL,
    -- When the worker began the step (UTC).
    "FinishedDate" timestamp without time zone,
    -- When the step finished with an outcome (UTC). Null while it is running.
    "AcknowledgedDate" timestamp without time zone,
    -- When the engine accepted the outcome. Null with a finished outcome means the engine has not yet been told, and the next delivery of the task reports it.
    CONSTRAINT "PK_ProcessStepLedger" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessStepLedger" IS 'One row for each process engine external task a Jube worker has picked up, written before the step runs and finished before the engine is told. It is what makes a step run once: when the engine redelivers a task whose lock expired, the stored outcome is replayed to the engine instead of repeating the step''s side effects.';
```

## ProcessStepLedger indexes

```sql
CREATE INDEX "IX_ProcessStepLedger_FinishedDate" ON "ProcessStepLedger" USING btree ("FinishedDate") WHERE "FinishedDate" IS NOT NULL;
CREATE INDEX "IX_ProcessStepLedger_TenantRegistryId_ProcessInstanceId" ON "ProcessStepLedger" USING btree ("TenantRegistryId", "ProcessInstanceId");
CREATE UNIQUE INDEX "UX_ProcessStepLedger_Tenant_ExternalTask" ON "ProcessStepLedger" USING btree ("TenantRegistryId", "ExternalTaskId");
```

## ProcessStepLedger relationships

The ProcessStepLedger table joins to these tables:

```text
"ProcessStepLedger"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessStepLedger" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessStepLedger table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ProcessStepLedger["ProcessStepLedger (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessStepLedger }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessStepLedger", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessStepLedger code

The ProcessStepLedger table is mapped by the class `Jube.Data.Poco.ProcessStepLedger` in `Jube.Data/Poco/ProcessStepLedger.cs`.
