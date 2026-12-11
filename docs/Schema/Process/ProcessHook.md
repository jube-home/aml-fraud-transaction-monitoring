---
layout: default
title: ProcessHook
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessHook

A case event: a rule that starts a process, or correlates a message into a waiting one, when a platform event of a given kind happens, for example when a case is created. Case events are the only way events reach the process engine. A case event may name only a definition whose latest version is approved, and may map only the variables the event is declared to expose.

The ProcessHook table is in the Process area of the database schema and has 27 columns.

Dynamic SQL may not read the ProcessHook table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessHook columns

ProcessHook: columns 1 to 14 of 27.

```sql
CREATE TABLE "ProcessHook" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Name" character varying(100) NOT NULL,
    "EventKindId" smallint NOT NULL,
    -- The platform event the case event listens to. The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.
    "ScopeId" integer,
    -- The case workflow the case event belongs to, by id. For activation rule matched, a model id. Null on an older case event that applies to every scope.
    "ModeId" smallint NOT NULL,
    -- 1 starts a new process instance, 2 correlates a message into the instance already waiting for the case.
    "DefinitionKey" character varying(64) NOT NULL,
    -- The BPMN process id the case event starts, or for mode 2 the process expected to be waiting. Its latest version must be approved.
    "MessageName" character varying(100),
    -- The message to correlate, for mode 2 only.
    "VariableMappingJson" text,
    -- JSON that maps values of the event to the variables passed to the process. Null passes the standard variables only.
    "ReEntrant" boolean DEFAULT (false) NOT NULL,
    -- False means the case event ignores events that were caused by a process step, which is what stops a process that changes a case from starting itself again through the same case event.
    "Enabled" boolean DEFAULT (true) NOT NULL,
    -- False pauses the case event; events that arrive meanwhile are not queued for it.
    "DedupePerBusinessKey" boolean DEFAULT (true) NOT NULL,
    -- True means one instance per case from this case event however many times the event arrives; false means one per delivered event.
    "MaxStartsPerMinute" integer DEFAULT (60) NOT NULL
    -- The most instances the case event may start in a minute. Events beyond it are retried later rather than dropped.
);
COMMENT ON TABLE "ProcessHook" IS 'A case event: a rule that starts a process, or correlates a message into a waiting one, when a platform event of a given kind happens, for example when a case is created. Case events are the only way events reach the process engine. A case event may name only a definition whose latest version is approved, and may map only the variables the event is declared to expose.';
```

ProcessHook: columns 15 to 27 of 27.

```sql
ALTER TABLE "ProcessHook" ADD COLUMN "MaxConcurrentInstances" integer DEFAULT (100) NOT NULL;
-- The most instances of the case event's definition that may be running at once. Events beyond it are retried later rather than dropped.
ALTER TABLE "ProcessHook" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "ProcessHook" ADD COLUMN "CreatedUser" character varying(255);
ALTER TABLE "ProcessHook" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "ProcessHook" ADD COLUMN "UpdatedUser" character varying(255);
ALTER TABLE "ProcessHook" ADD COLUMN "FormGuid" uuid;
-- The case workflow form this case event belongs to, by the form's stable guid, which is the same across the form's versions. When set the case event fires only for a submission of that form, starting one process for each submission; this is how a form runs a process. Null for an ordinary case event.
ALTER TABLE "ProcessHook" ADD COLUMN "BindingId" integer;
-- Set when the case event is managed by a process binding on a form, macro or status; such a case event is changed only by changing the binding.
ALTER TABLE "ProcessHook" ADD COLUMN "CompletionPolicyId" smallint DEFAULT (0) NOT NULL;
-- What the case may not do while an instance this case event started for it is still running: 0 nothing, 1 it may not be closed, 2 it may not leave the status the case event's binding is on.
ALTER TABLE "ProcessHook" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
ALTER TABLE "ProcessHook" ADD COLUMN "DeletedDate" timestamp without time zone;
-- When the row was logically deleted, in UTC.
ALTER TABLE "ProcessHook" ADD COLUMN "DeletedUser" character varying(255);
-- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
ALTER TABLE "ProcessHook" ADD COLUMN "ImportId" integer;
-- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "ProcessHook" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this case event is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

ProcessHook: constraints.

```sql
ALTER TABLE "ProcessHook" ADD CONSTRAINT "PK_ProcessHook" PRIMARY KEY ("Id");
```

## ProcessHook indexes

```sql
CREATE INDEX "IX_ProcessHook_BindingId" ON "ProcessHook" USING btree ("BindingId");
CREATE INDEX "IX_ProcessHook_TenantRegistryId_EventKindId" ON "ProcessHook" USING btree ("TenantRegistryId", "EventKindId");
```

## ProcessHook relationships

The ProcessHook table joins to these tables:

```text
"ProcessHook"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessHook" not readable by dynamic SQL)
"ProcessHook"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessHook" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessHook table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    ProcessHook["ProcessHook (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int ImportId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessHook }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ProcessHook }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessHook", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessHook code

The ProcessHook table is mapped by the class `Jube.Data.Poco.ProcessHook` in `Jube.Data/Poco/ProcessHook.cs`.
