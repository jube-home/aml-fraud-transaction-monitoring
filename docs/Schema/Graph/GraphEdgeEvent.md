---
layout: default
title: GraphEdgeEvent
parent: Graph Tables
grand_parent: Database Schema
generated: schema-constitution
---

# GraphEdgeEvent

One row per archived transaction that created or reinforced a GraphEdge: the evidence behind every edge, the source of flow tracing and playback, and the link from the picture to the Journal. Partitioned by month on OccurredDate.

The GraphEdgeEvent table is in the Graph area of the database schema and has 9 columns, partitioned by RANGE ("OccurredDate").

Dynamic SQL may not read the GraphEdgeEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## GraphEdgeEvent columns

```sql
CREATE TABLE "GraphEdgeEvent" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "GraphEdgeId" bigint NOT NULL,
    -- The edge the event created or reinforced, matching GraphEdge.Id.
    "ArchiveId" bigint NOT NULL,
    -- The Archive row the event comes from.
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    -- The transaction entry guid, shared with Archive and ArchiveKey.
    "ArchiveKeyVersion" integer,
    -- ArchiveKey.Version the event was built from, so reprocessing can retract it.
    "OccurredDate" timestamp without time zone NOT NULL,
    -- Archive.ReferenceDate when present, else CreatedDate (UTC).
    "Amount" double precision,
    -- The amount key value for money flow; null otherwise.
    "Retracted" smallint DEFAULT (0) NOT NULL,
    -- 1 when reprocessing replaced the transaction's keys and this event no longer counts.
    CONSTRAINT "GraphEdgeEvent_pkey" PRIMARY KEY ("OccurredDate", "Id")
) PARTITION BY RANGE ("OccurredDate");
COMMENT ON TABLE "GraphEdgeEvent" IS 'One row per archived transaction that created or reinforced a GraphEdge: the evidence behind every edge, the source of flow tracing and playback, and the link from the picture to the Journal. Partitioned by month on OccurredDate.';
```

## GraphEdgeEvent partitions

```sql
CREATE TABLE "GraphEdgeEventDefault" PARTITION OF "GraphEdgeEvent" DEFAULT;
```

## GraphEdgeEvent indexes

```sql
CREATE INDEX "IX_GraphEdgeEvent_Edge_Time" ON "GraphEdgeEvent" USING btree ("GraphEdgeId", "OccurredDate") INCLUDE ("Amount", "ArchiveId", "Retracted");
CREATE INDEX "IX_GraphEdgeEvent_Entry" ON "GraphEdgeEvent" USING btree ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_GraphEdgeEvent_Time" ON "GraphEdgeEvent" USING brin ("OccurredDate");
```

## GraphEdgeEvent relationships

The GraphEdgeEvent table joins to these tables:

```text
"GraphEdgeEvent"."ArchiveId" = "Archive"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
"GraphEdgeEvent"."GraphEdgeId" = "GraphEdge"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
"GraphEdgeEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the GraphEdgeEvent table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Archive {
        bigint Id PK
    }
    GraphEdge {
        bigint Id PK
    }
    GraphEdgeEvent["GraphEdgeEvent (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        bigint GraphEdgeId
        bigint ArchiveId
        timestamp OccurredDate PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    GraphEdgeEvent }o..|| Archive : "ArchiveId = Id, by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| GraphEdge : "GraphEdgeId = Id, by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphEdgeEvent", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## GraphEdgeEvent code

The GraphEdgeEvent table is mapped by the class `Jube.Data.Poco.GraphEdgeEvent` in `Jube.Data/Poco/GraphEdgeEvent.cs`.
