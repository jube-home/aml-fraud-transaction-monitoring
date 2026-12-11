---
layout: default
title: GraphPattern
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphPattern

A motif instance found by the pattern detectors over the money-flow events (fan-in, fan-out, gather-scatter, scatter-gather, temporal cycle, pass-through, smurfing, structuring window, dense block), with its members, parameters, score and the archive ids that are its evidence.

The GraphPattern table is in the Graph area of the database schema and has 16 columns.

Dynamic SQL may read the GraphPattern table.

## GraphPattern columns

```sql
CREATE TABLE "GraphPattern" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "KindId" smallint NOT NULL,
    -- As GraphPatternKind: 1 FanOut, 2 FanIn, 3 GatherScatter, 4 ScatterGather, 5 TemporalCycle, 6 PassThrough, 7 SmurfTypeOne, 8 SmurfTypeTwo, 9 StructuringWindow, 10 DenseBlock.
    "AnchorNodeId" bigint NOT NULL,
    -- The node the instance is anchored on, matching GraphNode.Id.
    "Score" double precision NOT NULL,
    -- Detector score; its meaning depends on the kind and is stated in Parameters.
    "WindowFrom" timestamp without time zone NOT NULL,
    -- Start of the period the instance covers (UTC).
    "WindowTo" timestamp without time zone NOT NULL,
    -- End of the period the instance covers (UTC).
    "Parameters" jsonb,
    -- Detector parameters and measured values as JSON.
    "ArchiveIds" bigint[],
    -- Archive ids of the transactions that form the instance.
    "MemberCount" integer DEFAULT (0) NOT NULL,
    -- Number of nodes in the instance.
    "CaseId" integer,
    -- The case opened from the pattern, when one was.
    "StateId" smallint DEFAULT (1) NOT NULL,
    -- As GraphPatternState: 1 New, 2 Seen, 3 Dismissed, 4 Cased.
    "FirstDetectedDate" timestamp without time zone NOT NULL,
    -- When a detector first found the instance (UTC).
    "LastDetectedDate" timestamp without time zone NOT NULL,
    -- When a detector last found the instance (UTC).
    "DecidedUser" text,
    -- The user who last marked the instance seen, dismissed or cased. Null while it is new.
    "DecidedDate" timestamp without time zone,
    -- When that decision was made (UTC). Null while it is new.
    CONSTRAINT "GraphPattern_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "GraphPattern" IS 'A motif instance found by the pattern detectors over the money-flow events (fan-in, fan-out, gather-scatter, scatter-gather, temporal cycle, pass-through, smurfing, structuring window, dense block), with its members, parameters, score and the archive ids that are its evidence.';
```

## GraphPattern indexes

```sql
CREATE UNIQUE INDEX "IX_GraphPattern_Identity" ON "GraphPattern" USING btree ("TenantRegistryId", "KindId", "AnchorNodeId", "WindowFrom");
CREATE INDEX "IX_GraphPattern_Tenant_State" ON "GraphPattern" USING btree ("TenantRegistryId", "StateId", "LastDetectedDate" DESC);
```

## GraphPattern relationships

The GraphPattern table joins to these tables:

```text
"GraphPattern"."CaseId" = "Case"."Id" (by name, many to zero or one)
"GraphPattern"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the GraphPattern table:

```text
"GraphPatternNode"."GraphPatternId" = "GraphPattern"."Id" (declared, many to one, "GraphPatternNode" not readable by dynamic SQL)
```

The diagram of the GraphPattern table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    GraphPattern {
        bigint Id PK
        int TenantRegistryId
        int CaseId
    }
    GraphPatternNode["GraphPatternNode (not readable by dynamic SQL)"] {
        bigint GraphPatternId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphPattern }o..o| Case : "CaseId = Id, by name"
    GraphPattern }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    GraphPatternNode }o--|| GraphPattern : "GraphPatternId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphPatternNode", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphPattern code

The GraphPattern table is mapped by the class `Jube.Data.Poco.GraphPattern` in `Jube.Data/Poco/GraphPattern.cs`.
