---
layout: default
title: EntityAnalysisModelSynchronisationNodeStatusEntry
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSynchronisationNodeStatusEntry

The heartbeat and last synchronised time of each engine node for a tenant, which is how a node that has stopped taking configuration changes is spotted.

The EntityAnalysisModelSynchronisationNodeStatusEntry table is in the Monitoring area of the database schema and has 8 columns.

Dynamic SQL may read the EntityAnalysisModelSynchronisationNodeStatusEntry table.

## EntityAnalysisModelSynchronisationNodeStatusEntry columns

```sql
CREATE TABLE "EntityAnalysisModelSynchronisationNodeStatusEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text,
    "HeartbeatDate" timestamp without time zone,
    "SynchronisedDate" timestamp without time zone,
    "TenantRegistryId" integer,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_EntityAnalysisModelSynchronisationNodeStatusEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelSynchronisationNodeStatusEntry_TenantRegi" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSynchronisationNodeStatusEntry" IS 'The heartbeat and last synchronised time of each engine node for a tenant, which is how a node that has stopped taking configuration changes is spotted.';
```

## EntityAnalysisModelSynchronisationNodeStatusEntry indexes

The EntityAnalysisModelSynchronisationNodeStatusEntry table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelSynchronisationNodeStatusEntry relationships

The EntityAnalysisModelSynchronisationNodeStatusEntry table joins to these tables:

```text
"EntityAnalysisModelSynchronisationNodeStatusEntry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelSynchronisationNodeStatusEntry table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelSynchronisationNodeStatusEntry {
        int Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelSynchronisationNodeStatusEntry }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelSynchronisationNodeStatusEntry code

The EntityAnalysisModelSynchronisationNodeStatusEntry table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSynchronisationNodeStatusEntry` in `Jube.Data/Poco/EntityAnalysisModelSynchronisationNodeStatusEntry.cs`.
