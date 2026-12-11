---
layout: default
title: EntityAnalysisModelAbstractionRuleVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelAbstractionRuleVersion

Audit history for EntityAnalysisModelAbstractionRule. On update the superseded EntityAnalysisModelAbstractionRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelAbstractionRuleId points back at the live row. See EntityAnalysisModelAbstractionRule for what the columns mean.

The EntityAnalysisModelAbstractionRuleVersion table is in the Models area of the database schema and has 34 columns.

Dynamic SQL may read the EntityAnalysisModelAbstractionRuleVersion table.

## EntityAnalysisModelAbstractionRuleVersion columns

EntityAnalysisModelAbstractionRuleVersion: columns 1 to 17 of 34.

```sql
CREATE TABLE "EntityAnalysisModelAbstractionRuleVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelAbstractionRuleId" integer,
    "EntityAnalysisModelId" integer,
    "BuilderRuleScript" text,
    "Name" text,
    "SearchKey" text,
    -- Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.
    "SearchFunctionTypeId" smallint,
    -- The aggregation computed over the matched historic transactions. 1=Count, 2=Distinct Count, 3=Sum, 4=Average, 5=Median, 6=Kurtosis, 7=Skew, 8=Standard Deviation, 11=Mode, 12=Same Count, 13=Actual Value, 14=Max, 15=Min, 16=Since, 17=Geometric Mean, 18=Harmonic Mean, 19=Trimmed Mean, 20=Winsorised Mean, 21=Exponentially Weighted Mean, 22=Root Mean Square, 23=Variance, 24=Range, 25=Interquartile Range, 26=Percentile, 27=Median Absolute Deviation, 28=Mean Absolute Deviation, 29=Coefficient Of Variation, 30=Entropy, 31=Gini Coefficient, 32=Nth Value, 33=First To Last Change, 34=Largest Step, 35=Count Above, 36=Count Below, 37=Share Above, 38=Sum Above, 39=Longest Run Above, 40=Last Value Z-Score, 41=Last Value Modified Z-Score, 42=Last Value Percentile Rank, 43=Last Value To Mean Ratio, 44=Trend Slope, 45=Autocorrelation, 46=Cursor Result (the number the rule assigned to Cursor.Result during the scan). The numbering is not contiguous: 9 and 10 are not in use. Functions 17 to 45 read their static parameters from SearchFunctionParameters.
    "CreatedDate" timestamp without time zone,
    "SearchInterval" text,
    "SearchValue" integer,
    "SearchFunctionKey" text,
    "Json" jsonb,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Search" smallint,
    "CreatedUser" text,
    "InheritedId" integer
);
COMMENT ON TABLE "EntityAnalysisModelAbstractionRuleVersion" IS 'Audit history for EntityAnalysisModelAbstractionRule. On update the superseded EntityAnalysisModelAbstractionRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelAbstractionRuleId points back at the live row. See EntityAnalysisModelAbstractionRule for what the columns mean.';
```

EntityAnalysisModelAbstractionRuleVersion: columns 18 to 34 of 34.

```sql
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "Deleted" smallint;
-- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "ResponsePayload" smallint;
-- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "Offset" smallint;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "OffsetTypeId" smallint;
-- Which part of the matched set of historic transactions the aggregation is taken over. 1=First, 2=Last, 3=Skip First, 4=Take Last.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "OffsetValue" integer;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "RuleScriptTypeId" smallint;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "IterationOrderId" smallint DEFAULT (1);
-- Order in which the cache records for the Search Key are presented to the rule cursor, the Offset reduction and the aggregation function. 1=Ascending (oldest first, the default), 2=Descending (most recent first). Null is treated as 1. The fetch itself is unchanged: it is always the most recent records up to the Search Key fetch limit.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "SearchFunctionParameters" jsonb;
-- Static parameters for the aggregation function selected by SearchFunctionTypeId, as a JSON object of parameter name to number, with 1 or 0 for a true or false parameter, for example {"trimFraction": 0.1}. Null or empty uses the default of every parameter. Only functions numbered 17 and above take parameters.
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Abstraction Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelAbstractionRule.
```

EntityAnalysisModelAbstractionRuleVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD CONSTRAINT "PK_EntityAnalysisModelAbstractionRuleVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelAbstractionRuleVersion" ADD CONSTRAINT "FK_EntityAnalysisModelAbstractionRuleVersion_EntityAnalysisMode" FOREIGN KEY ("EntityAnalysisModelAbstractionRuleId") REFERENCES "EntityAnalysisModelAbstractionRule" ("Id");
```

## EntityAnalysisModelAbstractionRuleVersion indexes

The EntityAnalysisModelAbstractionRuleVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelAbstractionRuleVersion relationships

The EntityAnalysisModelAbstractionRuleVersion table joins to these tables:

```text
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelAbstractionRuleVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelAbstractionRule {
        int Id PK
    }
    EntityAnalysisModelAbstractionRuleVersion {
        int Id PK
        int EntityAnalysisModelAbstractionRuleId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelAbstractionRuleVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelAbstractionRuleVersion }o--o| EntityAnalysisModelAbstractionRule : "EntityAnalysisModelAbstractionRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelAbstractionRuleVersion code

The EntityAnalysisModelAbstractionRuleVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelAbstractionRuleVersion` in `Jube.Data/Poco/EntityAnalysisModelAbstractionRuleVersion.cs`.
