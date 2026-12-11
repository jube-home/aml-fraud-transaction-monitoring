---
layout: default
title: EntityAnalysisModelSanction
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSanction

A sanction screening configuration for one model: which multipart string is screened, at what Levenshtein distance, how the matches are aggregated into a single value and how long a result is cached.

The EntityAnalysisModelSanction table is in the Models area of the database schema and has 29 columns.

Dynamic SQL may read the EntityAnalysisModelSanction table.

## EntityAnalysisModelSanction columns

EntityAnalysisModelSanction: columns 1 to 15 of 29.

```sql
CREATE TABLE "EntityAnalysisModelSanction" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "InheritedId" integer,
    "ResponsePayload" smallint
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
);
COMMENT ON TABLE "EntityAnalysisModelSanction" IS 'A sanction screening configuration for one model: which multipart string is screened, at what Levenshtein distance, how the matches are aggregated into a single value and how long a result is cached.';
```

EntityAnalysisModelSanction: columns 16 to 29 of 29.

```sql
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "ReportTable" smallint;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "CacheValue" integer;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "CacheInterval" text;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "AggregationTypeId" smallint;
-- How the Levenshtein distances of every matched sanction entry are combined into the one value rules see. 1=Sum, 2=Average, 3=Count, 4=Max, 5=Min, 6=First, 7=Last, 8=Confidence. Anything unrecognised, including NULL, behaves as 2 (Average).
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "MaxDistanceRatio" double precision;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "MaxCoverageRatio" double precision;
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "MatchAlgorithmId" smallint;
-- Enumeration (SanctionMatchAlgorithm): how a screened name is compared with a list entry. 1 Levenshtein edit distance per name part (the default when empty), 2 Jaro-Winkler similarity per name part, 3 Token set: the whole name compared ignoring the order of the parts, each part paired with its closest part and the score reduced for every part left unmatched.
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "MinimumSimilarity" double precision;
-- For Jaro-Winkler and Token set, the least similarity from 0 to 1 that counts as a match (0.9 when empty). Not used by Levenshtein.
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "Transliterate" smallint;
-- 1 means Cyrillic and Greek script is transliterated to Latin on both the screened name and the list entries before they are compared, so a name written in Cyrillic can match its Latin spelling; 0 or empty compares as written.
ALTER TABLE "EntityAnalysisModelSanction" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Sanction is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

EntityAnalysisModelSanction: constraints.

```sql
ALTER TABLE "EntityAnalysisModelSanction" ADD CONSTRAINT "PK_EntityAnalysisModelSanction" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelSanction" ADD CONSTRAINT "FK_EntityAnalysisModelSanction_EntityAnalysisModelId_EntityAnal" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelSanction" ADD CONSTRAINT "FK_EntityAnalysisModelSanction_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelSanction indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSanction_EntityAnalysisModelId_Deleted" ON "EntityAnalysisModelSanction" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelSanction_Guid" ON "EntityAnalysisModelSanction" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelSanction_ImportId" ON "EntityAnalysisModelSanction" USING btree ("ImportId");
```

## EntityAnalysisModelSanction relationships

The EntityAnalysisModelSanction table joins to these tables:

```text
"EntityAnalysisModelSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSanction"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelSanction table:

```text
"EntityAnalysisModelSanctionVersion"."EntityAnalysisModelSanctionId" = "EntityAnalysisModelSanction"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelSanction table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSanction {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelSanctionVersion {
        int EntityAnalysisModelSanctionId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelSanction }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelSanction }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelSanctionVersion }o--o| EntityAnalysisModelSanction : "EntityAnalysisModelSanctionId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelSanction code

The EntityAnalysisModelSanction table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSanction` in `Jube.Data/Poco/EntityAnalysisModelSanction.cs`.
