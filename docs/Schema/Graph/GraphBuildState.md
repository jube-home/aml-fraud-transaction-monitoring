---
layout: default
title: GraphBuildState
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphBuildState

Watermark and counters of the edge build, one row per edge definition per tenant.

The GraphBuildState table is in the Graph area of the database schema and has 11 columns.

Dynamic SQL may not read the GraphBuildState table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphBuildState columns

```sql
CREATE TABLE "GraphBuildState" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "GraphRegistryEdgeGuid" uuid NOT NULL,
    -- Guid of the edge definition the build state is for, matching GraphRegistryEdge.Guid.
    "LastArchiveKeyId" bigint DEFAULT (0) NOT NULL,
    -- The highest ArchiveKey.Id fully processed for this definition.
    "Nodes" bigint DEFAULT (0) NOT NULL,
    -- Number of nodes the build has written for the definition since its state was last reset.
    "Edges" bigint DEFAULT (0) NOT NULL,
    -- Number of edges the build has written for the definition since its state was last reset.
    "Events" bigint DEFAULT (0) NOT NULL,
    -- Number of edge events the build has written for the definition since its state was last reset.
    "LastRunDate" timestamp without time zone,
    -- When the edge build last ran for the definition (UTC).
    "LastBatchMilliseconds" integer,
    -- How long the last batch of the edge build took, in milliseconds.
    "StateId" smallint DEFAULT (1) NOT NULL,
    -- As GraphBuildStateKind: 1 Idle, 2 Running, 3 Failed, 4 WaitingForIndex.
    "Error" text,
    -- The failure of the last run, when StateId is 3. Null otherwise.
    CONSTRAINT "GraphBuildState_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphBuildState" IS 'Watermark and counters of the edge build, one row per edge definition per tenant.';
```

## GraphBuildState indexes

```sql
CREATE UNIQUE INDEX "IX_GraphBuildState_Def" ON "GraphBuildState" USING btree ("TenantRegistryId", "GraphRegistryEdgeGuid");
```

## GraphBuildState relationships

The GraphBuildState table joins to these tables:

```text
"GraphBuildState"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphBuildState" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphBuildState table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphBuildState["GraphBuildState (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphBuildState }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphBuildState", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphBuildState code

The GraphBuildState table is mapped by the class `Jube.Data.Poco.GraphBuildState` in `Jube.Data/Poco/GraphBuildState.cs`.
