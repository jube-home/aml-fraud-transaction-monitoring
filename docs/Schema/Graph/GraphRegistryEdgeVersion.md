---
layout: default
title: GraphRegistryEdgeVersion
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphRegistryEdgeVersion

Version history of GraphRegistryEdge: a copy of the row as it was before each update.

The GraphRegistryEdgeVersion table is in the Graph area of the database schema and has 35 columns.

Dynamic SQL may not read the GraphRegistryEdgeVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphRegistryEdgeVersion columns

GraphRegistryEdgeVersion: columns 1 to 18 of 35.

```sql
CREATE TABLE "GraphRegistryEdgeVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "GraphRegistryEdgeId" integer,
    -- The row this earlier state belongs to, matching GraphRegistryEdge.Id.
    "GraphRegistryId" integer,
    -- The parent registry.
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
    -- Half-life in days of the recency decay applied to the edge weight.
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
COMMENT ON TABLE "GraphRegistryEdgeVersion" IS 'Version history of GraphRegistryEdge: a copy of the row as it was before each update.';
```

GraphRegistryEdgeVersion: columns 19 to 35 of 35.

```sql
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "CreatedUser" text;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "Deleted" smallint;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "DeletedUser" text;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "Version" integer;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "IconName" text;
-- Lucide icon name drawn on the link in the graph and the legend; null draws a plain line.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "FromNodeIcon" text;
-- Lucide icon name for the node type of the from node; null lets the graph choose one from the node key name.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "ToNodeIcon" text;
-- Lucide icon name for the node type of the to node; null lets the graph choose one from the node key name.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Graph Registry Edge carried at the moment this superseded version was copied out of the live row in GraphRegistryEdge.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "EntityAnalysisModelGuid" uuid;
-- The model whose transactions make this edge. Null means every model of the tenant that carries both fields: rows written before this column existed, and the system case edge.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "HalfLifeInterval" text;
-- Version history copy of GraphRegistryEdge.HalfLifeInterval.
ALTER TABLE "GraphRegistryEdgeVersion" ADD COLUMN "HalfLifeValue" integer;
-- Version history copy of GraphRegistryEdge.HalfLifeValue.
```

GraphRegistryEdgeVersion: constraints.

```sql
ALTER TABLE "GraphRegistryEdgeVersion" ADD CONSTRAINT "PK_GraphRegistryEdgeVersion" PRIMARY KEY ("Id");
```

## GraphRegistryEdgeVersion indexes

```sql
CREATE INDEX "IX_GraphRegistryEdgeVersion_GraphRegistryEdgeId" ON "GraphRegistryEdgeVersion" USING btree ("GraphRegistryEdgeId");
```

## GraphRegistryEdgeVersion relationships

The GraphRegistryEdgeVersion table joins to these tables:

```text
"GraphRegistryEdgeVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryEdgeVersion"."GraphRegistryEdgeId" = "GraphRegistryEdge"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryEdgeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
```

The diagram of the GraphRegistryEdgeVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphRegistry {
        int Id PK
    }
    GraphRegistryEdge {
        int Id PK
    }
    GraphRegistryEdgeVersion["GraphRegistryEdgeVersion (not readable by dynamic SQL)"] {
        int Id PK
        int GraphRegistryEdgeId
        int GraphRegistryId
        int ImportId
    }
    Import {
        int Id PK
    }
    GraphRegistryEdgeVersion }o..o| GraphRegistry : "GraphRegistryId = Id, by name, not readable by dynamic SQL"
    GraphRegistryEdgeVersion }o..o| GraphRegistryEdge : "GraphRegistryEdgeId = Id, by name, not readable by dynamic SQL"
    GraphRegistryEdgeVersion }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphRegistryEdgeVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphRegistryEdgeVersion code

The GraphRegistryEdgeVersion table is mapped by the class `Jube.Data.Poco.GraphRegistryEdgeVersion` in `Jube.Data/Poco/GraphRegistryEdgeVersion.cs`.
