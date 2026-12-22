---
layout: default
title: ProcessOffer
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ProcessOffer

A process offered to people working a case in one case workflow status, or in a case workflow as the default for every status that offers nothing of its own. The offered processes are the only ones that can be started by hand on a case in that status. Keyed by the stable guid of the status or workflow. When nothing is offered for a case, none can be started by hand unless the ProcessOfferAnyWhenNoneConfigured setting is True.

The ProcessOffer table is in the Process area of the database schema and has 13 columns.

Dynamic SQL may not read the ProcessOffer table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ProcessOffer columns

```sql
CREATE TABLE "ProcessOffer" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identifier of the offer.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the offer belongs to.
    "EntityKindId" smallint NOT NULL,
    -- What the offer is attached to: 3 a case workflow status, 4 a case workflow (the default for statuses that offer nothing).
    "EntityGuid" uuid NOT NULL,
    -- The guid of the status or case workflow the process is offered on.
    "DefinitionKey" character varying(64) NOT NULL,
    -- The key of the approved BPMN process offered, the same key a process definition carries.
    "SortOrder" integer NOT NULL,
    -- The position of the process in the list shown to people, lowest first.
    "CreatedUser" character varying(200),
    -- The user who saved the list of offers this row belongs to.
    "CreatedDate" timestamp without time zone,
    -- When the offer was saved.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    CONSTRAINT "PK_ProcessOffer" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ProcessOffer" IS 'A process offered to people working a case in one case workflow status, or in a case workflow as the default for every status that offers nothing of its own. The offered processes are the only ones that can be started by hand on a case in that status. Keyed by the stable guid of the status or workflow. When nothing is offered for a case, none can be started by hand unless the ProcessOfferAnyWhenNoneConfigured setting is True.';
```

## ProcessOffer indexes

```sql
CREATE UNIQUE INDEX "UX_ProcessOffer_Entity_DefinitionKey" ON "ProcessOffer" USING btree ("TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey") WHERE "Deleted" = 0;
```

## ProcessOffer relationships

The ProcessOffer table joins to these tables:

```text
"ProcessOffer"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessOffer" not readable by dynamic SQL)
"ProcessOffer"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOffer" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ProcessOffer table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    ProcessOffer["ProcessOffer (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int ImportId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ProcessOffer }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    ProcessOffer }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ProcessOffer", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ProcessOffer code

The ProcessOffer table is mapped by the class `Jube.Data.Poco.ProcessOffer` in `Jube.Data/Poco/ProcessOffer.cs`.
