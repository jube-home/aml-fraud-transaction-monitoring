---
layout: default
title: GraphEntityMatch
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphEntityMatch

A candidate that two graph nodes are the same real-world entity, with the evidence for it. An analyst confirms or rejects it; confirmed matches are merged into one resolved entity by setting GraphNode.ResolvedEntityId, and undoing a decision takes the merge away again. Nothing is ever merged without a confirmation unless auto-confirm of hard identifiers is switched on.

The GraphEntityMatch table is in the Graph area of the database schema and has 13 columns.

Dynamic SQL may not read the GraphEntityMatch table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphEntityMatch columns

```sql
CREATE TABLE "GraphEntityMatch" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant both nodes belong to.
    "NodeIdA" bigint NOT NULL,
    -- The lower of the two node ids. Joins GraphNode on Id.
    "NodeIdB" bigint NOT NULL,
    -- The higher of the two node ids. Joins GraphNode on Id.
    "SourceId" smallint NOT NULL,
    -- Enumeration (GraphEntityMatchSource): 1 shared hard identifier, 2 fuzzy comparison of values.
    "Posterior" double precision NOT NULL,
    -- Estimated probability the nodes are the same entity, from the Fellegi-Sunter weights; a shared hard identifier is near certain. Evidence, not a decision.
    "Evidence" jsonb,
    -- JSON: what agreed and how much it weighed, for example the shared identifier and how many records share it, or the folded values, the similarity and the weights.
    "DecisionId" smallint NOT NULL,
    -- Enumeration (GraphEntityMatchDecision): 1 Pending, 2 Confirmed, 3 Rejected.
    "DecidedUser" text,
    -- Who confirmed or rejected it, or System when auto-confirmed.
    "DecidedDate" timestamp without time zone,
    -- UTC. When it was decided.
    "DecisionNote" character varying(500),
    -- Optional reason given with the decision.
    "CreatedDate" timestamp without time zone NOT NULL,
    "ResolvedEntityId" bigint,
    -- For a confirmed match, the id of the resolved entity both nodes now belong to (the lowest node id in the merged group); empty otherwise.
    CONSTRAINT "PK_GraphEntityMatch" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphEntityMatch" IS 'A candidate that two graph nodes are the same real-world entity, with the evidence for it. An analyst confirms or rejects it; confirmed matches are merged into one resolved entity by setting GraphNode.ResolvedEntityId, and undoing a decision takes the merge away again. Nothing is ever merged without a confirmation unless auto-confirm of hard identifiers is switched on.';
```

## GraphEntityMatch indexes

```sql
CREATE UNIQUE INDEX "IX_GraphEntityMatch_Pair" ON "GraphEntityMatch" USING btree ("TenantRegistryId", "NodeIdA", "NodeIdB");
CREATE INDEX "IX_GraphEntityMatch_Queue" ON "GraphEntityMatch" USING btree ("TenantRegistryId", "DecisionId", "Posterior" DESC);
```

## GraphEntityMatch relationships

The GraphEntityMatch table joins to these tables:

```text
"GraphEntityMatch"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEntityMatch" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphEntityMatch table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    GraphEntityMatch["GraphEntityMatch (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphEntityMatch }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphEntityMatch", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphEntityMatch code

The GraphEntityMatch table is mapped by the class `Jube.Data.Poco.GraphEntityMatch` in `Jube.Data/Poco/GraphEntityMatch.cs`.
