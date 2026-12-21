---
layout: default
title: GraphCommunity
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphCommunity

A community found by the nightly community detection over the hub-pruned tenant graph, with its size, density and the confirmed-case rate of its members. GraphNode.CommunityId points here. Rows not produced by the latest run are marked deleted.

The GraphCommunity table is in the Graph area of the database schema and has 11 columns.

Dynamic SQL may read the GraphCommunity table.

## GraphCommunity columns

```sql
CREATE TABLE "GraphCommunity" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Size" integer NOT NULL,
    -- Nodes in the community.
    "Density" double precision NOT NULL,
    -- Edges inside the community divided by the possible edges.
    "ConfirmedCount" integer DEFAULT (0) NOT NULL,
    -- Members whose case key closed as Confirmed.
    "ClosedCount" integer DEFAULT (0) NOT NULL,
    -- Members whose case key closed with any outcome.
    "ConfirmedRate" double precision,
    -- ConfirmedCount over members, null when no member has a closed case.
    "TenantRateRatio" double precision,
    -- ConfirmedRate over the tenant-wide confirmed rate; above 1 means riskier than typical.
    "Label" text,
    -- The dominant node types of the community, for the panel.
    "ComputedDate" timestamp without time zone NOT NULL,
    -- When the community detection that produced the community ran (UTC).
    "Deleted" smallint DEFAULT (0) NOT NULL,
    CONSTRAINT "GraphCommunity_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphCommunity" IS 'A community found by the nightly community detection over the hub-pruned tenant graph, with its size, density and the confirmed-case rate of its members. GraphNode.CommunityId points here. Rows not produced by the latest run are marked deleted.';
```

## GraphCommunity indexes

```sql
CREATE INDEX "IX_GraphCommunity_Tenant" ON "GraphCommunity" USING btree ("TenantRegistryId", "Deleted");
```

## GraphCommunity relationships

The GraphCommunity table joins to these tables:

```text
"GraphCommunity"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphCommunity table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphCommunity {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphCommunity }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphCommunity code

The GraphCommunity table is mapped by the class `Jube.Data.Poco.GraphCommunity` in `Jube.Data/Poco/GraphCommunity.cs`.
