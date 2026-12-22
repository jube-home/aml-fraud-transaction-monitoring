---
layout: default
title: GraphEdge
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphEdge

One aggregate edge per edge definition, from node and to node: the count, amounts, first and last seen and the recency-decayed weight terms, maintained incrementally by the edge build. See docs/Frontend/GraphNetworkAnalysisDesign.md section 4.3 for the weight.

The GraphEdge table is in the Graph area of the database schema and has 19 columns.

Dynamic SQL may read the GraphEdge table.

## GraphEdge columns

```sql
CREATE TABLE "GraphEdge" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "GraphRegistryEdgeGuid" uuid NOT NULL,
    -- The GraphRegistryEdge definition that derived this edge.
    "KindId" smallint NOT NULL,
    -- Edge kind copied from the definition, as GraphEdgeKind.
    "FromNodeId" bigint NOT NULL,
    -- The node the edge leaves, matching GraphNode.Id.
    "ToNodeId" bigint NOT NULL,
    -- The node the edge arrives at, matching GraphNode.Id.
    "Count" integer NOT NULL,
    -- Archived transactions behind the edge.
    "AmountSum" double precision DEFAULT (0) NOT NULL,
    -- Sum of the amount key over those transactions, for money flow.
    "FirstSeen" timestamp without time zone NOT NULL,
    -- The earliest transaction behind the edge (UTC).
    "LastSeen" timestamp without time zone NOT NULL,
    -- The latest transaction behind the edge (UTC).
    "DecayedCount" double precision NOT NULL,
    -- Sum over events of 2 to the power of minus (DecayedAt minus event time in days) over the half-life, as of DecayedAt.
    "DecayedAmount" double precision NOT NULL,
    -- The same decayed sum of ln(1 + amount / reference amount), as of DecayedAt.
    "DecayedAt" timestamp without time zone NOT NULL,
    -- The instant the decayed terms are stated at; readers bring them to now with one multiplication.
    "Specificity" real DEFAULT (1) NOT NULL,
    -- 1 / ln(2 + k) for an identity edge through an identifier shared by k entities; 1 for money flow.
    "Confidence" real DEFAULT (1) NOT NULL,
    -- 1 for exact identifiers; the match posterior for resolution edges.
    "Weight" real NOT NULL,
    -- KindPrior times Confidence times Specificity times (1 + ln(1 + DecayedCount)) times (1 + DecayedAmount).
    "FromHub" smallint DEFAULT (0) NOT NULL,
    -- Denormalised GraphNode.Hub of the from node, so traversal can exclude hubs from the index alone.
    "ToHub" smallint DEFAULT (0) NOT NULL,
    -- Denormalised GraphNode.Hub of the to node.
    "Restricted" smallint DEFAULT (0) NOT NULL,
    -- Copied from the definition: 1 when visible only to roles granted on the registry.
    CONSTRAINT "GraphEdge_pkey" PRIMARY KEY ("Id"),
    CONSTRAINT "GraphEdge_FromNodeId_fkey" FOREIGN KEY ("FromNodeId") REFERENCES "GraphNode" ("Id"),
    CONSTRAINT "GraphEdge_ToNodeId_fkey" FOREIGN KEY ("ToNodeId") REFERENCES "GraphNode" ("Id")
);
COMMENT ON TABLE "GraphEdge" IS 'One aggregate edge per edge definition, from node and to node: the count, amounts, first and last seen and the recency-decayed weight terms, maintained incrementally by the edge build. See docs/Frontend/GraphNetworkAnalysisDesign.md section 4.3 for the weight.';
```

## GraphEdge indexes

```sql
CREATE UNIQUE INDEX "IX_GraphEdge_Def_From_To" ON "GraphEdge" USING btree ("TenantRegistryId", "GraphRegistryEdgeGuid", "FromNodeId", "ToNodeId");
CREATE INDEX "IX_GraphEdge_From" ON "GraphEdge" USING btree ("TenantRegistryId", "FromNodeId", "KindId", "LastSeen") INCLUDE ("ToNodeId", "Weight", "Count", "AmountSum", "ToHub", "GraphRegistryEdgeGuid", "Restricted");
CREATE INDEX "IX_GraphEdge_FromNodeId" ON "GraphEdge" USING btree ("FromNodeId");
CREATE INDEX "IX_GraphEdge_From_NoHub" ON "GraphEdge" USING btree ("TenantRegistryId", "FromNodeId", "Weight" DESC) INCLUDE ("ToNodeId", "KindId", "LastSeen") WHERE "ToHub" = 0;
CREATE INDEX "IX_GraphEdge_To" ON "GraphEdge" USING btree ("TenantRegistryId", "ToNodeId", "KindId", "LastSeen") INCLUDE ("FromNodeId", "Weight", "Count", "AmountSum", "FromHub", "GraphRegistryEdgeGuid", "Restricted");
CREATE INDEX "IX_GraphEdge_ToNodeId" ON "GraphEdge" USING btree ("ToNodeId");
CREATE INDEX "IX_GraphEdge_To_NoHub" ON "GraphEdge" USING btree ("TenantRegistryId", "ToNodeId", "Weight" DESC) INCLUDE ("FromNodeId", "KindId", "LastSeen") WHERE "FromHub" = 0;
```

## GraphEdge relationships

The GraphEdge table joins to these tables:

```text
"GraphEdge"."FromNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphEdge"."ToNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphEdge"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the GraphEdge table:

```text
"GraphEdgeEvent"."GraphEdgeId" = "GraphEdge"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
```

The diagram of the GraphEdge table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphEdge {
        bigint Id PK
        int TenantRegistryId
        bigint FromNodeId FK
        bigint ToNodeId FK
    }
    GraphEdgeEvent["GraphEdgeEvent (not readable by dynamic SQL)"] {
        bigint GraphEdgeId
    }
    GraphNode {
        bigint Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphEdge }o--|| GraphNode : "FromNodeId = Id, declared"
    GraphEdge }o--|| GraphNode : "ToNodeId = Id, declared"
    GraphEdge }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| GraphEdge : "GraphEdgeId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphEdgeEvent", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphEdge code

The GraphEdge table is mapped by the class `Jube.Data.Poco.GraphEdge` in `Jube.Data/Poco/GraphEdge.cs`.
