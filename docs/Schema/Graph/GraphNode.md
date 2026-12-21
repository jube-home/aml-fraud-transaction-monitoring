---
layout: default
title: GraphNode
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphNode

A node of the tenant-wide graph: one row per (report key name, value) seen on any archived transaction that an active GraphRegistryEdge pairs. Carries the cached graph features the nightly jobs compute (degree, hubs, components, communities, centralities, distance to confirmed true positives, propagation score). Derived; never edited by hand.

The GraphNode table is in the Graph area of the database schema and has 30 columns.

Dynamic SQL may read the GraphNode table.

## GraphNode columns

GraphNode: columns 1 to 15 of 30.

```sql
CREATE TABLE "GraphNode" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Key" text NOT NULL,
    -- The ArchiveKey.Key name, which is also the node type (AccountId, DeviceId, Ip).
    "Value" text NOT NULL,
    -- The key value as text, normalised from whichever typed ArchiveKey column was populated.
    "Hub" smallint DEFAULT (0) NOT NULL,
    -- 1 when the node is above its edge definition's hub threshold (a public IP, a payroll account): traversal does not pass through it unless asked.
    "HubOverrideId" smallint DEFAULT (0) NOT NULL,
    -- Tenant override of hub detection, as GraphHubOverride: 0 none, 1 never a hub, 2 always a hub.
    "HubByEdgeGuids" uuid[],
    -- The GraphRegistryEdge guids under which the node was found to be a hub.
    "Degree" integer DEFAULT (0) NOT NULL,
    -- Distinct neighbours over all edge kinds.
    "DegreeMoney" integer DEFAULT (0) NOT NULL,
    -- Distinct neighbours over money-flow edges.
    "DegreeIdentity" integer DEFAULT (0) NOT NULL,
    -- Distinct neighbours over identity-link edges.
    "HubNeighbourCount" integer DEFAULT (0) NOT NULL,
    -- How many of the node's neighbours are hubs, kept because sitting behind a shared IP is itself a fact.
    "ResolvedEntityId" bigint,
    -- The GraphNode this node resolves to after entity resolution; null when not merged.
    "ComponentId" bigint,
    -- Connected component the node belongs to (the lowest node id in it), from the nightly union-find.
    "ComponentSize" integer,
    -- Size of that component.
    "CommunityId" bigint
    -- The GraphCommunity the node belongs to, from the nightly community detection.
);
COMMENT ON TABLE "GraphNode" IS 'A node of the tenant-wide graph: one row per (report key name, value) seen on any archived transaction that an active GraphRegistryEdge pairs. Carries the cached graph features the nightly jobs compute (degree, hubs, components, communities, centralities, distance to confirmed true positives, propagation score). Derived; never edited by hand.';
```

GraphNode: columns 16 to 30 of 30.

```sql
ALTER TABLE "GraphNode" ADD COLUMN "CoreNumber" integer;
-- k-core number: the densest core the node survives in.
ALTER TABLE "GraphNode" ADD COLUMN "PageRank" double precision;
-- PageRank on the hub-pruned tenant graph.
ALTER TABLE "GraphNode" ADD COLUMN "HubScore" double precision;
-- HITS hub score.
ALTER TABLE "GraphNode" ADD COLUMN "AuthorityScore" double precision;
-- HITS authority score.
ALTER TABLE "GraphNode" ADD COLUMN "ClusteringCoefficient" double precision;
-- Local clustering coefficient: how many of the node's neighbours are themselves connected.
ALTER TABLE "GraphNode" ADD COLUMN "DistanceToConfirmed" smallint;
-- Hop distance to the nearest case key whose case closed as Confirmed, capped at 4; null when none within the cap.
ALTER TABLE "GraphNode" ADD COLUMN "ConfirmedWithin1" integer;
-- Distinct confirmed case keys within one hop.
ALTER TABLE "GraphNode" ADD COLUMN "ConfirmedWithin2" integer;
-- Distinct confirmed case keys within two hops.
ALTER TABLE "GraphNode" ADD COLUMN "ConfirmedWithin3" integer;
-- Distinct confirmed case keys within three hops.
ALTER TABLE "GraphNode" ADD COLUMN "DistanceToNotConfirmed" smallint;
-- Hop distance to the nearest case key whose case closed as Not confirmed, the negative evidence.
ALTER TABLE "GraphNode" ADD COLUMN "PropagationScore" double precision;
-- Seed propagation score from confirmed and not-confirmed seeds; a score, not a probability.
ALTER TABLE "GraphNode" ADD COLUMN "Statistics" jsonb;
-- Vertex statistics as JSON: sum, mean, min, max, median, variance, skew and kurtosis of inbound and outbound amounts and inter-arrival times, round-amount share, pass-through ratio and median hold.
ALTER TABLE "GraphNode" ADD COLUMN "FirstSeen" timestamp without time zone NOT NULL;
-- Earliest archived transaction the node appeared on (UTC).
ALTER TABLE "GraphNode" ADD COLUMN "LastSeen" timestamp without time zone NOT NULL;
-- Latest archived transaction the node appeared on (UTC).
ALTER TABLE "GraphNode" ADD COLUMN "ComputedDate" timestamp without time zone;
-- When the cached features were last computed (UTC); null until the first nightly run.
```

GraphNode: constraints.

```sql
ALTER TABLE "GraphNode" ADD CONSTRAINT "GraphNode_pkey" PRIMARY KEY ("Id");
```

## GraphNode indexes

```sql
CREATE INDEX "IX_GraphNode_Tenant_Community" ON "GraphNode" USING btree ("TenantRegistryId", "CommunityId") WHERE "CommunityId" IS NOT NULL;
CREATE INDEX "IX_GraphNode_Tenant_Component" ON "GraphNode" USING btree ("TenantRegistryId", "ComponentId") WHERE "ComponentId" IS NOT NULL;
CREATE INDEX "IX_GraphNode_Tenant_Hub" ON "GraphNode" USING btree ("TenantRegistryId", "Key") WHERE "Hub" = 1;
CREATE UNIQUE INDEX "IX_GraphNode_Tenant_Key_Value" ON "GraphNode" USING btree ("TenantRegistryId", "Key", "Value");
```

## GraphNode relationships

The GraphNode table joins to these tables:

```text
"GraphNode"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the GraphNode table:

```text
"GraphEdge"."FromNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphEdge"."ToNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphNodeTag"."GraphNodeId" = "GraphNode"."Id" (by name, many to one)
"GraphPatternNode"."GraphNodeId" = "GraphNode"."Id" (by name, many to one, "GraphPatternNode" not readable by dynamic SQL)
```

The diagram of the GraphNode table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphEdge {
        bigint FromNodeId FK
        bigint ToNodeId FK
    }
    GraphNode {
        bigint Id PK
        int TenantRegistryId
    }
    GraphNodeTag {
        bigint GraphNodeId
    }
    GraphPatternNode["GraphPatternNode (not readable by dynamic SQL)"] {
        bigint GraphNodeId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphEdge }o--|| GraphNode : "FromNodeId = Id, declared"
    GraphEdge }o--|| GraphNode : "ToNodeId = Id, declared"
    GraphNode }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    GraphNodeTag }o..|| GraphNode : "GraphNodeId = Id, by name"
    GraphPatternNode }o..|| GraphNode : "GraphNodeId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphPatternNode", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphNode code

The GraphNode table is mapped by the class `Jube.Data.Poco.GraphNode` in `Jube.Data/Poco/GraphNode.cs`.
