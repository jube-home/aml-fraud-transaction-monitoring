---
layout: default
title: ErasureRequest
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ErasureRequest

A governed request to erase everything held about one subject, identified by an archive key name and value. A second person approves it, and the engine then removes the archived transactions, their keys, tags and versions, the subject's graph nodes and edges, and nulls the payload copy on closed cases. The row is kept as the record of the erasure with its counts, and holds no personal data other than the key value itself.

The ErasureRequest table is in the Governance area of the database schema and has 19 columns.

Dynamic SQL may not read the ErasureRequest table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ErasureRequest columns

```sql
CREATE TABLE "ErasureRequest" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the subject belongs to.
    "KeyName" character varying(200) NOT NULL,
    -- The archive key name the subject is identified by, for example AccountId.
    "KeyValue" character varying(500) NOT NULL,
    -- The key value of the subject, exactly as archived.
    "Reason" character varying(1000) NOT NULL,
    -- Why the erasure was requested, for example the data subject request reference.
    "StateId" smallint NOT NULL,
    -- Enumeration (ErasureState): 1 Pending approval, 2 Approved and waiting for the engine, 3 Executed, 4 Rejected, 5 Retracted, 6 Refused.
    "RefusalReasonId" smallint,
    -- Enumeration (ErasureRefusalReason): 1 Legal hold, 2 Open case, 3 Inside the retention minimum, 4 Nothing found. Set when the state is Refused.
    "ArchiveRowsFound" integer,
    -- How many archived transactions matched the subject when the request was made or executed.
    "ArchiveRowsRemoved" integer,
    -- How many archived transactions were removed.
    "GraphNodesRemoved" integer,
    -- How many graph nodes for the subject were removed.
    "GraphEdgesRemoved" integer,
    -- How many graph edges touching those nodes were removed.
    "CasePayloadsNulled" integer,
    -- How many closed cases had their copy of the payload cleared. The cases themselves are kept.
    "RequestedUser" text NOT NULL,
    -- Who asked. Never the approver.
    "RequestedDate" timestamp without time zone NOT NULL,
    -- UTC. When it was asked.
    "DecidedUser" text,
    -- Who approved, rejected or retracted it.
    "DecidedDate" timestamp without time zone,
    -- UTC. When it was decided.
    "DecisionNote" character varying(1000),
    -- The reason given with the decision.
    "ExecutedDate" timestamp without time zone,
    -- UTC. When the engine executed or refused it.
    CONSTRAINT "PK_ErasureRequest" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ErasureRequest" IS 'A governed request to erase everything held about one subject, identified by an archive key name and value. A second person approves it, and the engine then removes the archived transactions, their keys, tags and versions, the subject''s graph nodes and edges, and nulls the payload copy on closed cases. The row is kept as the record of the erasure with its counts, and holds no personal data other than the key value itself.';
```

## ErasureRequest indexes

```sql
CREATE UNIQUE INDEX "IX_ErasureRequest_Guid" ON "ErasureRequest" USING btree ("Guid");
CREATE INDEX "IX_ErasureRequest_State" ON "ErasureRequest" USING btree ("TenantRegistryId", "StateId");
```

## ErasureRequest relationships

The ErasureRequest table joins to these tables:

```text
"ErasureRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ErasureRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ErasureRequest table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ErasureRequest["ErasureRequest (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ErasureRequest }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ErasureRequest", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ErasureRequest code

The ErasureRequest table is mapped by the class `Jube.Data.Poco.ErasureRequest` in `Jube.Data/Poco/ErasureRequest.cs`.
