---
layout: default
title: GraphRegistryEdge
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphRegistryEdge

One kind of edge derived for a GraphRegistry: two report keys (ArchiveKey.Key names) that occur on the same archived transaction make an edge between their values. Everything else about the graph (nodes, weights, hubs, communities, features) is derived from these rows by the graph jobs.

The GraphRegistryEdge table is in the Graph area of the database schema and has 35 columns.

Dynamic SQL may read the GraphRegistryEdge table.

## GraphRegistryEdge columns

GraphRegistryEdge: columns 1 to 18 of 35.

```sql
CREATE TABLE "GraphRegistryEdge" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "GraphRegistryId" integer,
    -- The parent registry.
    "Guid" uuid,
    -- Globally unique identifier; derived GraphEdge rows carry it as GraphRegistryEdgeGuid.
    "Name" text,
    -- Edge type as shown in the legend and the edge filter, such as Shares device or Pays. Unique within the registry.
    "KindId" smallint,
    -- Kind of edge, as GraphEdgeKind: 1 Identity link (undirected, a key shares an identifier), 2 Money flow (directed, from pays to), 3 Ownership (directed), 4 Resolution (same entity, written by the resolver and never configured), 5 Case (the system In case edge, never configured).
    "FromKey" text,
    -- The ArchiveKey.Key whose value is the from node, usually the account or customer key.
    "ToKey" text,
    -- The ArchiveKey.Key whose value is the to node, such as a device id, an IP or a beneficiary account.
    "FromNodeKey" text,
    -- The node type the from value is stored under; null means FromKey. Lets a counterparty field such as ToAccountId land on the same node type as AccountId so chains connect.
    "ToNodeKey" text,
    -- The node type the to value is stored under; null means ToKey.
    "AmountKey" text,
    -- For money flow, the ArchiveKey.Key holding the amount; the field must itself be flagged Report Table on the model.
    "HalfLifeDays" integer,
    -- Calculated by the application from HalfLifeInterval and HalfLifeValue on every write; kept for queries. Half-life in days of the recency decay applied to the edge weight.
    "KindPrior" double precision,
    -- Prior strength of this edge type in weights and propagation, 0 to 1.
    "HubThreshold" integer,
    -- Distinct from-nodes above which a to-node is a hub; null means the 99.9th percentile of the degree distribution, recomputed hourly.
    "MinimumAmount" double precision,
    -- Money flow below this amount is not an edge.
    "Hard" smallint,
    -- 1 when the link is hard evidence of the same controller (national id, card, bank account, phone) and collapses into one resolved entity; 0 for a soft link (device, IP, address) that stays a weighted edge.
    "Restricted" smallint,
    -- 1 when the edge is visible only to roles granted on the registry.
    "Active" smallint,
    -- 1 when edges of this kind are built and shown.
    "Locked" smallint
    -- 1 when the row is read-only.
);
COMMENT ON TABLE "GraphRegistryEdge" IS 'One kind of edge derived for a GraphRegistry: two report keys (ArchiveKey.Key names) that occur on the same archived transaction make an edge between their values. Everything else about the graph (nodes, weights, hubs, communities, features) is derived from these rows by the graph jobs.';
```

GraphRegistryEdge: columns 19 to 35 of 35.

```sql
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "CreatedUser" text;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "Deleted" smallint;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "DeletedUser" text;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "Version" integer;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "InheritedId" integer;
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "IconName" text;
-- Lucide icon name drawn on the link in the graph and the legend; null draws a plain line.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "FromNodeIcon" text;
-- Lucide icon name for the node type of the from node; null lets the graph choose one from the node key name.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "ToNodeIcon" text;
-- Lucide icon name for the node type of the to node; null lets the graph choose one from the node key name.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Graph Registry Edge is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "EntityAnalysisModelGuid" uuid;
-- The model whose transactions make this edge. Null means every model of the tenant that carries both fields: rows written before this column existed, and the system case edge.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "HalfLifeInterval" text;
-- Unit of the half-life of the recency decay: d days, m months of 30 days, y years of 365 days. Read with HalfLifeValue.
ALTER TABLE "GraphRegistryEdge" ADD COLUMN "HalfLifeValue" integer;
-- How many HalfLifeInterval units the half-life of the recency decay lasts. Null means 90 days.
```

GraphRegistryEdge: constraints.

```sql
ALTER TABLE "GraphRegistryEdge" ADD CONSTRAINT "PK_GraphRegistryEdge" PRIMARY KEY ("Id");
ALTER TABLE "GraphRegistryEdge" ADD CONSTRAINT "FK_GraphRegistryEdge_GraphRegistryId_GraphRegistry_Id" FOREIGN KEY ("GraphRegistryId") REFERENCES "GraphRegistry" ("Id");
```

## GraphRegistryEdge indexes

```sql
CREATE INDEX "IX_GraphRegistryEdge_GraphRegistryId_Deleted" ON "GraphRegistryEdge" USING btree ("GraphRegistryId", "Deleted");
CREATE INDEX "IX_GraphRegistryEdge_Guid" ON "GraphRegistryEdge" USING btree ("Guid");
```

## GraphRegistryEdge relationships

The GraphRegistryEdge table joins to these tables:

```text
"GraphRegistryEdge"."GraphRegistryId" = "GraphRegistry"."Id" (declared, many to zero or one)
"GraphRegistryEdge"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

These tables join to the GraphRegistryEdge table:

```text
"GraphRegistryEdgeVersion"."GraphRegistryEdgeId" = "GraphRegistryEdge"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
```

The diagram of the GraphRegistryEdge table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphRegistry {
        int Id PK
    }
    GraphRegistryEdge {
        int Id PK
        int GraphRegistryId FK
        int ImportId
    }
    GraphRegistryEdgeVersion["GraphRegistryEdgeVersion (not readable by dynamic SQL)"] {
        int GraphRegistryEdgeId
    }
    Import {
        int Id PK
    }
    GraphRegistryEdge }o--o| GraphRegistry : "GraphRegistryId = Id, declared"
    GraphRegistryEdge }o..o| Import : "ImportId = Id, by name"
    GraphRegistryEdgeVersion }o..o| GraphRegistryEdge : "GraphRegistryEdgeId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphRegistryEdgeVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphRegistryEdge code

The GraphRegistryEdge table is mapped by the class `Jube.Data.Poco.GraphRegistryEdge` in `Jube.Data/Poco/GraphRegistryEdge.cs`.
