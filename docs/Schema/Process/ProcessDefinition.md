---
layout: default
title: ProcessDefinition
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessDefinition

A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind and its process or decision id (DefinitionKey). The catalogue, not the process engine, is the source of truth for definitions: the engine holds only what was deployed from here, and a rebuilt engine is repopulated from the approved versions. One row per key; every edit is a new ProcessDefinitionVersion.

The ProcessDefinition table is in the Process area of the database schema and has 14 columns.

Dynamic SQL may not read the ProcessDefinition table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessDefinition columns

```sql
CREATE TABLE "ProcessDefinition" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "DefinitionKey" character varying(64) NOT NULL,
    -- The BPMN process id or DMN decision id the definition is known by.
    "KindId" smallint NOT NULL,
    -- 1 for a BPMN process, 2 for a DMN decision table.
    "Name" character varying(100) NOT NULL,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "ProcessTypeId" smallint,
    -- What the process is for, which decides where it is offered and which steps it may use: 1 a case (case events, case forms, case and decision steps), 2 the approval of a change to a model (approval steps), 3 Ask Jooby (agent steps, no case and no forms), 4 a transaction matched by an activation rule (no case and no forms). Null for a process with no type, which is offered everywhere except to a model approval. Set when the process is first saved and never changed.
    "DefaultTemplateGuid" uuid,
    -- The Guid of the DefaultProcessDefinition template this definition was copied from or adopted into when the default processes were provisioned or reset. Non-null means the definition is a default of the platform; NULL means a person authored it. Never changed by editing the definition and never shown in the form.
    CONSTRAINT "PK_ProcessDefinition" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessDefinition" IS 'A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind and its process or decision id (DefinitionKey). The catalogue, not the process engine, is the source of truth for definitions: the engine holds only what was deployed from here, and a rebuilt engine is repopulated from the approved versions. One row per key; every edit is a new ProcessDefinitionVersion.';
```

## ProcessDefinition indexes

```sql
CREATE UNIQUE INDEX "UX_ProcessDefinition_Tenant_Kind_Key" ON "ProcessDefinition" USING btree ("TenantRegistryId", "KindId", "DefinitionKey") WHERE "Deleted" = 0;
```

## ProcessDefinition relationships

The ProcessDefinition table joins to these tables:

```text
"ProcessDefinition"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinition" not readable by dynamic SQL)
"ProcessDefinition"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDefinition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the ProcessDefinition table:

```text
"ProcessDefinitionVersion"."ProcessDefinitionId" = "ProcessDefinition"."Id" (declared, many to one, "ProcessDefinitionVersion" not readable by dynamic SQL, "ProcessDefinition" not readable by dynamic SQL)
```

The diagram of the ProcessDefinition table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    ProcessDefinition["ProcessDefinition (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int ImportId
    }
    ProcessDefinitionVersion["ProcessDefinitionVersion (not readable by dynamic SQL)"] {
        int ProcessDefinitionId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessDefinition }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ProcessDefinition }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    ProcessDefinitionVersion }o--|| ProcessDefinition : "ProcessDefinitionId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessDefinition", "ProcessDefinitionVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessDefinition code

The ProcessDefinition table is mapped by the class `Jube.Data.Poco.ProcessDefinition` in `Jube.Data/Poco/ProcessDefinition.cs`.
