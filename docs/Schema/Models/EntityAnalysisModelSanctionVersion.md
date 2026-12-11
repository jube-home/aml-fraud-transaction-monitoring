---
layout: default
title: EntityAnalysisModelSanctionVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSanctionVersion

Audit history for EntityAnalysisModelSanction. On update the superseded EntityAnalysisModelSanction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelSanctionId points back at the live row. See EntityAnalysisModelSanction for what the columns mean.

The EntityAnalysisModelSanctionVersion table is in the Models area of the database schema and has 29 columns.

Dynamic SQL may read the EntityAnalysisModelSanctionVersion table.

## EntityAnalysisModelSanctionVersion columns

EntityAnalysisModelSanctionVersion: columns 1 to 15 of 29.

```sql
CREATE TABLE "EntityAnalysisModelSanctionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelSanctionId" integer,
    "EntityAnalysisModelId" integer,
    "MultipartStringDataName" text,
    "Distance" smallint,
    "Name" text,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "InheritedId" integer
);
COMMENT ON TABLE "EntityAnalysisModelSanctionVersion" IS 'Audit history for EntityAnalysisModelSanction. On update the superseded EntityAnalysisModelSanction row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelSanctionId points back at the live row. See EntityAnalysisModelSanction for what the columns mean.';
```

EntityAnalysisModelSanctionVersion: columns 16 to 29 of 29.

```sql
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "ResponsePayload" smallint;
-- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "CacheValue" integer;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "CacheInterval" text;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "AggregationTypeId" smallint;
-- How the Levenshtein distances of every matched sanction entry are combined into the one value rules see. 1=Sum, 2=Average, 3=Count, 4=Max, 5=Min, 6=First, 7=Last, 8=Confidence. Anything unrecognised, including NULL, behaves as 2 (Average).
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "MaxDistanceRatio" double precision;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "MaxCoverageRatio" double precision;
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "MatchAlgorithmId" smallint;
-- Enumeration (SanctionMatchAlgorithm): how a screened name is compared with a list entry. 1 Levenshtein edit distance per name part (the default when empty), 2 Jaro-Winkler similarity per name part, 3 Token set: the whole name compared ignoring the order of the parts, each part paired with its closest part and the score reduced for every part left unmatched.
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "MinimumSimilarity" double precision;
-- For Jaro-Winkler and Token set, the least similarity from 0 to 1 that counts as a match (0.9 when empty). Not used by Levenshtein.
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "Transliterate" smallint;
-- 1 means Cyrillic and Greek script is transliterated to Latin on both the screened name and the list entries before they are compared, so a name written in Cyrillic can match its Latin spelling; 0 or empty compares as written.
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Sanction carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelSanction.
```

EntityAnalysisModelSanctionVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD CONSTRAINT "PK_EntityAnalysisModelSanctionVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelSanctionVersion" ADD CONSTRAINT "FK_EntityAnalysisModelSanctionVersion_EntityAnalysisModelSancti" FOREIGN KEY ("EntityAnalysisModelSanctionId") REFERENCES "EntityAnalysisModelSanction" ("Id");
```

## EntityAnalysisModelSanctionVersion indexes

The EntityAnalysisModelSanctionVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelSanctionVersion relationships

The EntityAnalysisModelSanctionVersion table joins to these tables:

```text
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelSanctionId" = "EntityAnalysisModelSanction"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelSanctionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSanction {
        int Id PK
    }
    EntityAnalysisModelSanctionVersion {
        int Id PK
        int EntityAnalysisModelSanctionId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelSanctionVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelSanctionVersion }o--o| EntityAnalysisModelSanction : "EntityAnalysisModelSanctionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelSanctionVersion code

The EntityAnalysisModelSanctionVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSanctionVersion` in `Jube.Data/Poco/EntityAnalysisModelSanctionVersion.cs`.
