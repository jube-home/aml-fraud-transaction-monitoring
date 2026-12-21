---
layout: default
title: GraphRegistry
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphRegistry

A named graph configuration of a tenant: which kinds of edge are derived from the archived report keys, and how the graph is shown by default. It is a standalone tool, listed in the Graph directory, and a Case Workflow may reference one so that the case page shows the network around the case key. Mirrors VisualisationRegistry.

The GraphRegistry table is in the Graph area of the database schema and has 25 columns.

Dynamic SQL may read the GraphRegistry table.

## GraphRegistry columns

```sql
CREATE TABLE "GraphRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the graph registry.
    "Guid" uuid,
    -- Globally unique identifier used by Case Workflows and role grants to address the registry.
    "TenantRegistryId" integer,
    -- The tenant the registry belongs to.
    "Name" text,
    -- Display name, unique per tenant (case-insensitive).
    "Active" smallint,
    -- 1 when the registry is in use: its edges are built and it can be shown.
    "Locked" smallint,
    -- 1 when the registry is read-only.
    "ContextKindId" smallint,
    -- Where the registry is shown, as VisualisationContextKind: 1 Directory, 2 Case.
    "DefaultLayoutId" smallint,
    -- Layout the canvas opens with, as GraphLayout: 1 Force, 2 Radial, 3 Flow, 4 Hierarchy.
    "DefaultHops" smallint,
    -- How many hops the neighbourhood opens with, 1 to 3.
    "DefaultWindowDays" integer,
    -- Calculated by the application from DefaultWindowInterval and DefaultWindowValue on every write; kept for queries. The time window in days the canvas opens with.
    "RenderCap" integer,
    -- The most nodes drawn before clusters collapse into one node; at most 150.
    "HubPolicyId" smallint,
    -- How hubs are treated on the canvas, as GraphHubPolicy: 1 Hidden, 2 Collapsed.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "InheritedId" integer,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Graph Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "DefaultWindowInterval" text,
    -- Unit of the time window the canvas opens with: d days, m months of 30 days, y years of 365 days. Read with DefaultWindowValue.
    "DefaultWindowValue" integer,
    -- How many DefaultWindowInterval units the time window the canvas opens with lasts. Null means 30 days.
    CONSTRAINT "PK_GraphRegistry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphRegistry" IS 'A named graph configuration of a tenant: which kinds of edge are derived from the archived report keys, and how the graph is shown by default. It is a standalone tool, listed in the Graph directory, and a Case Workflow may reference one so that the case page shows the network around the case key. Mirrors VisualisationRegistry.';
```

## GraphRegistry indexes

```sql
CREATE INDEX "IX_GraphRegistry_Guid" ON "GraphRegistry" USING btree ("Guid");
CREATE INDEX "IX_GraphRegistry_TenantRegistryId_Deleted" ON "GraphRegistry" USING btree ("TenantRegistryId", "Deleted");
```

## GraphRegistry relationships

The GraphRegistry table joins to these tables:

```text
"GraphRegistry"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (mapped in code, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the GraphRegistry table:

```text
"GraphRegistryEdge"."GraphRegistryId" = "GraphRegistry"."Id" (declared, many to zero or one)
"GraphRegistryEdgeVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
```

The GraphRegistry table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"GraphRegistryRole"."GraphRegistryGuid" = "GraphRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL)
```

The diagram of the GraphRegistry table shows it with 6 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphRegistry {
        int Id PK
        uuid Guid
        int TenantRegistryId
        int ImportId
    }
    GraphRegistryEdge {
        int GraphRegistryId FK
    }
    GraphRegistryEdgeVersion["GraphRegistryEdgeVersion (not readable by dynamic SQL)"] {
        int GraphRegistryId
    }
    GraphRegistryRole["GraphRegistryRole (not readable by dynamic SQL)"] {
        uuid GraphRegistryGuid
    }
    GraphRegistryVersion["GraphRegistryVersion (not readable by dynamic SQL)"] {
        int GraphRegistryId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphRegistry }o..o| Import : "ImportId = Id, by name"
    GraphRegistry }o..o| TenantRegistry : "TenantRegistryId = Id, mapped in code, not readable by dynamic SQL"
    GraphRegistryEdge }o--o| GraphRegistry : "GraphRegistryId = Id, declared"
    GraphRegistryEdgeVersion }o..o| GraphRegistry : "GraphRegistryId = Id, by name, not readable by dynamic SQL"
    GraphRegistryRole }o..o{ GraphRegistry : "GraphRegistryGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| GraphRegistry : "GraphRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphRegistryEdgeVersion", "GraphRegistryRole", "GraphRegistryVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphRegistry code

The GraphRegistry table is mapped by the class `Jube.Data.Poco.GraphRegistry` in `Jube.Data/Poco/GraphRegistry.cs`.
