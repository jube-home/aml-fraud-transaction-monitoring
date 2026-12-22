---
layout: default
title: EntityAnalysisModelAbstractionRule
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelAbstractionRule

An abstraction: a rule evaluated over the entity's own recent history rather than the transaction in front of it, defined by a search key, an interval and an aggregation function. These are the counters most fraud rules are actually built from.

The EntityAnalysisModelAbstractionRule table is in the Models area of the database schema and has 36 columns.

Dynamic SQL may read the EntityAnalysisModelAbstractionRule table.

## EntityAnalysisModelAbstractionRule columns

EntityAnalysisModelAbstractionRule: columns 1 to 18 of 36.

```sql
CREATE TABLE "EntityAnalysisModelAbstractionRule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "InheritedId" integer,
    "Version" integer,
    "DeletedDate" timestamp without time zone
);
COMMENT ON TABLE "EntityAnalysisModelAbstractionRule" IS 'An abstraction: a rule evaluated over the entity''s own recent history rather than the transaction in front of it, defined by a search key, an interval and an aggregation function. These are the counters most fraud rules are actually built from.';
```

EntityAnalysisModelAbstractionRule: columns 19 to 36 of 36.

```sql
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "Deleted" smallint;
-- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "ResponsePayload" smallint;
-- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "Offset" smallint;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "OffsetTypeId" smallint;
-- Which part of the matched set of historic transactions the aggregation is taken over. 1=First, 2=Last, 3=Skip First, 4=Take Last.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "OffsetValue" integer;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "CoderRuleScript" text;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "RuleScriptTypeId" smallint;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "Compiled" smallint;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "CompileError" text;
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "IterationOrderId" smallint DEFAULT (1);
-- Order in which the cache records for the Search Key are presented to the rule cursor, the Offset reduction and the aggregation function. 1=Ascending (oldest first, the default), 2=Descending (most recent first). Null is treated as 1. The fetch itself is unchanged: it is always the most recent records up to the Search Key fetch limit.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "SearchFunctionParameters" jsonb;
-- Static parameters for the aggregation function selected by SearchFunctionTypeId, as a JSON object of parameter name to number, with 1 or 0 for a true or false parameter, for example {"trimFraction": 0.1}. Null or empty uses the default of every parameter. Only functions numbered 17 and above take parameters.
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Abstraction Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

EntityAnalysisModelAbstractionRule: constraints.

```sql
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD CONSTRAINT "PK_EntityAnalysisModelAbstractionRule" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD CONSTRAINT "FK_EntityAnalysisModelAbstractionRule_EntityAnalysisModelId_Ent" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelAbstractionRule" ADD CONSTRAINT "FK_EntityAnalysisModelAbstractionRule_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelAbstractionRule indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelAbstractionRule_EntityAnalysisModelId_Del" ON "EntityAnalysisModelAbstractionRule" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelAbstractionRule_Guid" ON "EntityAnalysisModelAbstractionRule" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelAbstractionRule_ImportId" ON "EntityAnalysisModelAbstractionRule" USING btree ("ImportId");
```

## EntityAnalysisModelAbstractionRule relationships

The EntityAnalysisModelAbstractionRule table joins to these tables:

```text
"EntityAnalysisModelAbstractionRule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelAbstractionRule"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelAbstractionRule table:

```text
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (by name, many to zero or one)
"EntityAnalysisModelAbstractionRuleVersion"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelAbstractionRule table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveEntityAnalysisModelAbstractionEntry {
        int EntityAnalysisModelAbstractionRuleId
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelAbstractionRule {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelAbstractionRuleVersion {
        int EntityAnalysisModelAbstractionRuleId FK
    }
    Import {
        int Id PK
    }
    ArchiveEntityAnalysisModelAbstractionEntry }o..o| EntityAnalysisModelAbstractionRule : "EntityAnalysisModelAbstractionRuleId = Id, by name"
    EntityAnalysisModelAbstractionRule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelAbstractionRule }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelAbstractionRuleVersion }o--o| EntityAnalysisModelAbstractionRule : "EntityAnalysisModelAbstractionRuleId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelAbstractionRule code

The EntityAnalysisModelAbstractionRule table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelAbstractionRule` in `Jube.Data/Poco/EntityAnalysisModelAbstractionRule.cs`.
