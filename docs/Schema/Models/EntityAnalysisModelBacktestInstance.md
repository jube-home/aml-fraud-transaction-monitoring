---
layout: default
title: EntityAnalysisModelBacktestInstance
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelBacktestInstance

One backtest of a rule against archived data, claimed by a server and heartbeating while it works, recording how much was scanned and evaluated and what the result was.

The EntityAnalysisModelBacktestInstance table is in the Models area of the database schema and has 23 columns.

Dynamic SQL may read the EntityAnalysisModelBacktestInstance table.

## EntityAnalysisModelBacktestInstance columns

```sql
CREATE TABLE "EntityAnalysisModelBacktestInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EntityAnalysisModelId" integer NOT NULL,
    "RuleType" text NOT NULL,
    "RuleId" integer,
    "Request" jsonb NOT NULL,
    "Status" smallint NOT NULL,
    "Scanned" bigint DEFAULT (0) NOT NULL,
    "Evaluated" bigint DEFAULT (0) NOT NULL,
    "Progress" double precision DEFAULT (0) NOT NULL,
    "Result" jsonb,
    "Error" text,
    "CreatedDate" timestamp without time zone NOT NULL,
    "CreatedUser" text,
    "StartedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "HeartbeatDate" timestamp without time zone,
    "ClaimedBy" text,
    "ClaimedDate" timestamp without time zone,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    CONSTRAINT "PK_EntityAnalysisModelBacktestInstance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelBacktestInstance" IS 'One backtest of a rule against archived data, claimed by a server and heartbeating while it works, recording how much was scanned and evaluated and what the result was.';
```

## EntityAnalysisModelBacktestInstance indexes

```sql
CREATE UNIQUE INDEX "IX_EntityAnalysisModelBacktestInstance_Guid" ON "EntityAnalysisModelBacktestInstance" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelBacktestInstance_Status_CreatedDate" ON "EntityAnalysisModelBacktestInstance" USING btree ("Status", "CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelBacktestInstance_TenantRegistryId_EntityA" ON "EntityAnalysisModelBacktestInstance" USING btree ("TenantRegistryId", "EntityAnalysisModelId", "RuleType", "RuleId");
```

## EntityAnalysisModelBacktestInstance relationships

The EntityAnalysisModelBacktestInstance table joins to these tables:

```text
"EntityAnalysisModelBacktestInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one)
"EntityAnalysisModelBacktestInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelBacktestInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelBacktestInstance {
        int Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelBacktestInstance }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelBacktestInstance }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelBacktestInstance code

The EntityAnalysisModelBacktestInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelBacktestInstance` in `Jube.Data/Poco/EntityAnalysisModelBacktestInstance.cs`.
