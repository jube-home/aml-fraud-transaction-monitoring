---
layout: default
title: ProcessBinding
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessBinding

A process attached to one case workflow form, macro or status, or a process that decides closing the cases of a case workflow, set up on that entity and elective: nothing happens until a row exists and is enabled. Keyed by the entity's stable guid, which is the same across its versions, so the versioned entity tables are untouched. A form, macro or status binding maintains one managed hook that does the starting; a case workflow binding has no hook and is consulted when a case is closed.

The ProcessBinding table is in the Process area of the database schema and has 25 columns.

Dynamic SQL may not read the ProcessBinding table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessBinding columns

```sql
CREATE TABLE "ProcessBinding" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EntityKindId" smallint NOT NULL,
    -- Enumeration (ProcessBindingEntityKind): 1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action (the category a note is filed under), 6 model, 7 release hook of a model.
    "EntityGuid" uuid NOT NULL,
    -- The guid of the form, macro, status or case workflow the process is attached to.
    "DefinitionKey" character varying(64) NOT NULL,
    -- The BPMN process id the binding starts or asks to decide. Its latest version must be approved.
    "ModeId" smallint NOT NULL,
    -- 1 starts a process when the entity is used (form submitted, macro run, case moved into the status). 2 asks a process to decide: closing a case of the workflow becomes a decision request that the process applies or rejects.
    "VariableMappingJson" text,
    -- JSON that maps values of the event to the variables the process is started with. Null passes the standard variables only.
    "ReEntrant" boolean NOT NULL,
    -- True lets the binding react to a use of the entity that was itself caused by a process step. False prevents loops.
    "Enabled" boolean NOT NULL,
    -- False switches the binding off without removing it.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(200),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(200),
    "DecisionKindId" smallint DEFAULT (0) NOT NULL,
    -- 0 for a process started when the entity is used. Otherwise the decision a process takes in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note, as in CaseDecisionRequest.KindId, and 9 the approval of a change to a model or to its configuration. One binding per entity and decision.
    "CompletionPolicyId" smallint DEFAULT (0) NOT NULL,
    -- For a binding that starts a process (decision 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running. Copied to the managed hook.
    "ExpireAfterHours" integer,
    -- Calculated by the application from ExpireAfterInterval and ExpireAfterValue on every write; kept for queries. For a binding that decides an action: the hours after which a request still waiting is expired. Null means it never expires by itself.
    "RequiredApprovers" integer DEFAULT (1) NOT NULL,
    -- For a binding that decides an action: the number of different people, other than the requester, who must have completed a task of the process before its apply step will act. At least 1. The diagram can ask for more through the requiredApprovers variable and never fewer.
    "AllowOutside" boolean DEFAULT (true) NOT NULL,
    -- For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. True leaves them usable.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "ExpireAfterInterval" text,
    -- Unit of the wait before a request expires: h hours, d days. Read with ExpireAfterValue.
    "ExpireAfterValue" integer,
    -- How many ExpireAfterInterval units the wait before a request expires lasts. Null means a waiting request never expires by itself.
    CONSTRAINT "PK_ProcessBinding" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessBinding" IS 'A process attached to one case workflow form, macro or status, or a process that decides closing the cases of a case workflow, set up on that entity and elective: nothing happens until a row exists and is enabled. Keyed by the entity''s stable guid, which is the same across its versions, so the versioned entity tables are untouched. A form, macro or status binding maintains one managed hook that does the starting; a case workflow binding has no hook and is consulted when a case is closed.';
```

## ProcessBinding indexes

```sql
CREATE UNIQUE INDEX "UX_ProcessBinding_Entity" ON "ProcessBinding" USING btree ("TenantRegistryId", "EntityKindId", "EntityGuid", "DecisionKindId") WHERE "Deleted" = 0;
```

## ProcessBinding relationships

The ProcessBinding table joins to these tables:

```text
"ProcessBinding"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessBinding" not readable by dynamic SQL)
"ProcessBinding"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessBinding" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessBinding table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    ProcessBinding["ProcessBinding (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int ImportId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessBinding }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ProcessBinding }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessBinding", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessBinding code

The ProcessBinding table is mapped by the class `Jube.Data.Poco.ProcessBinding` in `Jube.Data/Poco/ProcessBinding.cs`.
