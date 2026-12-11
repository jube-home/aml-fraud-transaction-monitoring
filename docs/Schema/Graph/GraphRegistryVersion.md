---
layout: default
title: GraphRegistryVersion
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphRegistryVersion

Version history of GraphRegistry: a copy of the row as it was before each update.

The GraphRegistryVersion table is in the Graph area of the database schema and has 25 columns.

Dynamic SQL may not read the GraphRegistryVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphRegistryVersion columns

```sql
CREATE TABLE "GraphRegistryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the graph registry.
    "GraphRegistryId" integer,
    -- The row this earlier state belongs to, matching GraphRegistry.Id.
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
    -- The time window in days the canvas opens with.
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
    -- The Description the Graph Registry carried at the moment this superseded version was copied out of the live row in GraphRegistry.
    "DefaultWindowInterval" text,
    -- Version history copy of GraphRegistry.DefaultWindowInterval.
    "DefaultWindowValue" integer,
    -- Version history copy of GraphRegistry.DefaultWindowValue.
    CONSTRAINT "PK_GraphRegistryVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphRegistryVersion" IS 'Version history of GraphRegistry: a copy of the row as it was before each update.';
```

## GraphRegistryVersion indexes

```sql
CREATE INDEX "IX_GraphRegistryVersion_GraphRegistryId" ON "GraphRegistryVersion" USING btree ("GraphRegistryId");
```

## GraphRegistryVersion relationships

The GraphRegistryVersion table joins to these tables:

```text
"GraphRegistryVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
"GraphRegistryVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
"GraphRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphRegistryVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphRegistry {
        int Id PK
    }
    GraphRegistryVersion["GraphRegistryVersion (not readable by dynamic SQL)"] {
        int Id PK
        int GraphRegistryId
        int TenantRegistryId
        int ImportId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphRegistryVersion }o..o| GraphRegistry : "GraphRegistryId = Id, by name, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphRegistryVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphRegistryVersion code

The GraphRegistryVersion table is mapped by the class `Jube.Data.Poco.GraphRegistryVersion` in `Jube.Data/Poco/GraphRegistryVersion.cs`.
