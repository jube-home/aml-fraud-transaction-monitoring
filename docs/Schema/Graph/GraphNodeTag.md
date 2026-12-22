---
layout: default
title: GraphNodeTag
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphNodeTag

Per node and tag name, the graph distance in hops to the nearest transaction or case carrying that tag, with the counts of tagged nodes within one, two and three hops. Rewritten per tenant by every distance cycle; a node absent for a tag is beyond the distance cap.

The GraphNodeTag table is in the Graph area of the database schema and has 12 columns.

Dynamic SQL may read the GraphNodeTag table.

## GraphNodeTag columns

```sql
CREATE TABLE "GraphNodeTag" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "GraphNodeId" bigint NOT NULL,
    -- The node the distances are measured from, matching GraphNode.Id.
    "Tag" text NOT NULL,
    -- The tag name.
    "Distance" smallint NOT NULL,
    -- Hops from the node to the nearest node carrying the tag; 0 when the node itself carries it.
    "Within1" integer DEFAULT (0) NOT NULL,
    -- Number of nodes carrying the tag within one hop.
    "Within2" integer DEFAULT (0) NOT NULL,
    -- Number of nodes carrying the tag within two hops.
    "Within3" integer DEFAULT (0) NOT NULL,
    -- Number of nodes carrying the tag within three hops.
    "ComputedDate" timestamp without time zone NOT NULL,
    -- When the distance cycle that wrote the row ran (UTC).
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "GraphNodeTag_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphNodeTag" IS 'Per node and tag name, the graph distance in hops to the nearest transaction or case carrying that tag, with the counts of tagged nodes within one, two and three hops. Rewritten per tenant by every distance cycle; a node absent for a tag is beyond the distance cap.';
```

## GraphNodeTag indexes

```sql
CREATE UNIQUE INDEX "IX_GraphNodeTag_Node_Tag" ON "GraphNodeTag" USING btree ("GraphNodeId", "Tag");
CREATE INDEX "IX_GraphNodeTag_Tenant_Tag" ON "GraphNodeTag" USING btree ("TenantRegistryId", "Tag", "Distance") WHERE "Deleted" = 0;
```

## GraphNodeTag relationships

The GraphNodeTag table joins to these tables:

```text
"GraphNodeTag"."GraphNodeId" = "GraphNode"."Id" (by name, many to one)
"GraphNodeTag"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphNodeTag table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphNode {
        bigint Id PK
    }
    GraphNodeTag {
        bigint Id PK
        int TenantRegistryId
        bigint GraphNodeId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphNodeTag }o..|| GraphNode : "GraphNodeId = Id, by name"
    GraphNodeTag }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphNodeTag code

The GraphNodeTag table is mapped by the class `Jube.Data.Poco.GraphNodeTag` in `Jube.Data/Poco/GraphNodeTag.cs`.
