---
layout: default
title: GraphPatternNode
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphPatternNode

The members of a GraphPattern with their role (source, intermediary, sink, member).

The GraphPatternNode table is in the Graph area of the database schema and has 4 columns.

Dynamic SQL may not read the GraphPatternNode table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphPatternNode columns

```sql
CREATE TABLE "GraphPatternNode" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "GraphPatternId" bigint NOT NULL,
    -- The pattern instance the member belongs to, matching GraphPattern.Id.
    "GraphNodeId" bigint NOT NULL,
    -- The node that is the member, matching GraphNode.Id.
    "Role" text NOT NULL,
    -- The part the node plays in the instance: source, intermediary, sink or member.
    CONSTRAINT "GraphPatternNode_pkey" PRIMARY KEY ("Id"),
    CONSTRAINT "GraphPatternNode_GraphPatternId_fkey" FOREIGN KEY ("GraphPatternId") REFERENCES "GraphPattern" ("Id")
);
COMMENT ON TABLE "GraphPatternNode" IS 'The members of a GraphPattern with their role (source, intermediary, sink, member).';
```

## GraphPatternNode indexes

```sql
CREATE INDEX "IX_GraphPatternNode_Node" ON "GraphPatternNode" USING btree ("GraphNodeId");
CREATE INDEX "IX_GraphPatternNode_Pattern" ON "GraphPatternNode" USING btree ("GraphPatternId");
```

## GraphPatternNode relationships

The GraphPatternNode table joins to these tables:

```text
"GraphPatternNode"."GraphNodeId" = "GraphNode"."Id" (by name, many to one, "GraphPatternNode" not readable by dynamic SQL)
"GraphPatternNode"."GraphPatternId" = "GraphPattern"."Id" (declared, many to one, "GraphPatternNode" not readable by dynamic SQL)
```

The diagram of the GraphPatternNode table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphNode {
        bigint Id PK
    }
    GraphPattern {
        bigint Id PK
    }
    GraphPatternNode["GraphPatternNode (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint GraphPatternId FK
        bigint GraphNodeId
    }
    GraphPatternNode }o..|| GraphNode : "GraphNodeId = Id, by name, not readable by dynamic SQL"
    GraphPatternNode }o--|| GraphPattern : "GraphPatternId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphPatternNode". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphPatternNode code

The GraphPatternNode table is mapped by the class `Jube.Data.Poco.GraphPatternNode` in `Jube.Data/Poco/GraphPatternNode.cs`.
