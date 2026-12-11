---
layout: default
title: EntityAnalysisModelReprocessingRuleInstance
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelReprocessingRuleInstance

One run of a reprocessing rule, claimed by a server, recording how much was available, sampled, matched and processed, and where it got to.

The EntityAnalysisModelReprocessingRuleInstance table is in the Models area of the database schema and has 30 columns.

Dynamic SQL may read the EntityAnalysisModelReprocessingRuleInstance table.

## EntityAnalysisModelReprocessingRuleInstance columns

EntityAnalysisModelReprocessingRuleInstance: columns 1 to 15 of 30.

```sql
CREATE TABLE "EntityAnalysisModelReprocessingRuleInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelReprocessingRuleId" integer,
    "StatusId" smallint,
    -- How far the reprocessing instance has got. 0=Not Allocated, 1=Allocated, 2=Initial Count, 3=Processing, 4=Completed, 5=Failed. An instance is only picked up by a server while it is still 0, at which point it is set to 1.
    "CreatedDate" timestamp without time zone,
    "StartedDate" timestamp without time zone,
    "AvailableCount" bigint,
    "SampledCount" bigint,
    "MatchedCount" bigint,
    "ProcessedCount" bigint,
    "CompletedDate" timestamp without time zone,
    "ErrorCount" bigint,
    "ReferenceDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text
);
COMMENT ON TABLE "EntityAnalysisModelReprocessingRuleInstance" IS 'One run of a reprocessing rule, claimed by a server, recording how much was available, sampled, matched and processed, and where it got to.';
```

EntityAnalysisModelReprocessingRuleInstance: columns 16 to 30 of 30.

```sql
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "CreatedUser" text;
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "WindowFromDate" timestamp without time zone;
-- UTC-naive reference date. Start of the window the run read: the newest archived reference date of the model less the rule's interval, fixed when the engine claimed the run. Null for a run made before this was recorded or not yet claimed.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "WindowToDate" timestamp without time zone;
-- End of the window the run read: the newest archived reference date of the model when the engine claimed the run.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "SnapshotDate" timestamp without time zone;
-- UTC. Only archive records created at or before this moment were read, so records archived while the run was working are left out.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "RuleScriptTypeId" smallint;
-- Which form of the rule the run used. 1=Builder, 2=Coder. A copy taken when the run was claimed.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "RuleScript" text;
-- The rule text the run tested each record against, as the user wrote it. A copy taken when the run was claimed, so it stays true after the rule is edited.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "ReprocessingSample" double precision;
-- Percentage, 0 to 100, of records in the window drawn at random before the rule was tested. A copy taken when the run was claimed.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "RewrittenCount" bigint;
-- Matched records whose replay differed from the archived record and were rewritten.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "UnchangedCount" bigint;
-- Matched records whose replay equalled the archived record and were left as they were.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "NoGatewayMatchCount" bigint;
-- Matched records left as they were because the replay matched no Gateway Rule.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "PartialHistoryCount" bigint;
-- Matched records where an abstraction kept its archived value, or was computed over partial history, because the cache no longer covers its window.
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD COLUMN "FailureCategoryId" smallint;
-- Why a failed run failed. 1=Unexpected error, 2=Rule could not be loaded, 3=Rule empty or does not parse, 4=Rule does not compile, 5=Compiled rule has no Match function, 6=Interval not valid. Null unless StatusId is 5.
```

EntityAnalysisModelReprocessingRuleInstance: constraints.

```sql
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD CONSTRAINT "PK_EntityAnalysisModelReprocessingRuleInstance" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelReprocessingRuleInstance" ADD CONSTRAINT "FK_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisMo" FOREIGN KEY ("EntityAnalysisModelReprocessingRuleId") REFERENCES "EntityAnalysisModelReprocessingRule" ("Id");
```

## EntityAnalysisModelReprocessingRuleInstance indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisMo" ON "EntityAnalysisModelReprocessingRuleInstance" USING btree ("EntityAnalysisModelReprocessingRuleId", "Deleted");
```

## EntityAnalysisModelReprocessingRuleInstance relationships

The EntityAnalysisModelReprocessingRuleInstance table joins to these tables:

```text
"EntityAnalysisModelReprocessingRuleInstance"."EntityAnalysisModelReprocessingRuleId" = "EntityAnalysisModelReprocessingRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelReprocessingRuleInstance table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelReprocessingRule {
        int Id PK
    }
    EntityAnalysisModelReprocessingRuleInstance {
        int Id PK
        int EntityAnalysisModelReprocessingRuleId FK
    }
    EntityAnalysisModelReprocessingRuleInstance }o--o| EntityAnalysisModelReprocessingRule : "EntityAnalysisModelReprocessingRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelReprocessingRuleInstance code

The EntityAnalysisModelReprocessingRuleInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelReprocessingRuleInstance` in `Jube.Data/Poco/EntityAnalysisModelReprocessingRuleInstance.cs`.
