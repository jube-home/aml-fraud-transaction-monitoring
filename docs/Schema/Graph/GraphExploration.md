---
layout: default
title: GraphExploration
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphExploration

A saved exploration on the Graph page, per user: the seed, window, layout, edge filter and expanded nodes as an address string, like CaseSearchFilter. Never versioned and never approved.

The GraphExploration table is in the Graph area of the database schema and has 11 columns.

Dynamic SQL may not read the GraphExploration table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphExploration columns

```sql
CREATE TABLE "GraphExploration" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "User" text NOT NULL,
    -- The user who saved it; explorations are private.
    "Name" text NOT NULL,
    "GraphRegistryGuid" uuid NOT NULL,
    -- Guid of the Graph Registry the exploration is on.
    "Address" text NOT NULL,
    -- The Graph page address (query string) that restores the view.
    "Pinned" jsonb,
    -- Optional pinned node positions as JSON, passed to the layout as anchors.
    "CreatedDate" timestamp without time zone NOT NULL,
    "UpdatedDate" timestamp without time zone,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    "DeletedDate" timestamp without time zone,
    CONSTRAINT "GraphExploration_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphExploration" IS 'A saved exploration on the Graph page, per user: the seed, window, layout, edge filter and expanded nodes as an address string, like CaseSearchFilter. Never versioned and never approved.';
```

## GraphExploration indexes

```sql
CREATE INDEX "IX_GraphExploration_Tenant_User" ON "GraphExploration" USING btree ("TenantRegistryId", "User", "Deleted");
```

## GraphExploration relationships

The GraphExploration table joins to these tables:

```text
"GraphExploration"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphExploration" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphExploration table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphExploration["GraphExploration (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphExploration }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphExploration", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphExploration code

The GraphExploration table is mapped by the class `Jube.Data.Poco.GraphExploration` in `Jube.Data/Poco/GraphExploration.cs`.
