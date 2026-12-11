---
layout: default
title: EntityAnalysisModelTtlCounter
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelTtlCounter

A time to live counter: a count of occurrences of a data value over a rolling interval, maintained incrementally rather than queried, which is what lets velocity rules run at invocation speed.

The EntityAnalysisModelTtlCounter table is in the Models area of the database schema and has 26 columns.

Dynamic SQL may read the EntityAnalysisModelTtlCounter table.

## EntityAnalysisModelTtlCounter columns

EntityAnalysisModelTtlCounter: columns 1 to 13 of 26.

```sql
CREATE TABLE "EntityAnalysisModelTtlCounter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "EntityAnalysisModelId" integer,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Version" integer,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "TtlCounterInterval" text,
    "TtlCounterValue" integer
);
COMMENT ON TABLE "EntityAnalysisModelTtlCounter" IS 'A time to live counter: a count of occurrences of a data value over a rolling interval, maintained incrementally rather than queried, which is what lets velocity rules run at invocation speed.';
```

EntityAnalysisModelTtlCounter: columns 14 to 26 of 26.

```sql
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "ResponsePayload" smallint;
-- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "ReportTable" text;
-- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "TtlCounterDataName" text;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "OnlineAggregation" smallint;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "EnableLiveForever" smallint;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "Guid" uuid;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "ImportId" integer;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "ResolutionInterval" text;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "TtlCounterDataValue" text;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "EnableSum" smallint;
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Ttl Counter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
```

EntityAnalysisModelTtlCounter: constraints.

```sql
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD CONSTRAINT "PK_EntityAnalysisModelTtlCounter" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD CONSTRAINT "FK_EntityAnalysisModelTtlCounter_EntityAnalysisModelId_EntityAn" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "EntityAnalysisModelTtlCounter" ADD CONSTRAINT "FK_EntityAnalysisModelTtlCounter_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## EntityAnalysisModelTtlCounter indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelTtlCounter_EntityAnalysisModelId_Deleted" ON "EntityAnalysisModelTtlCounter" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelTtlCounter_Guid" ON "EntityAnalysisModelTtlCounter" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelTtlCounter_ImportId" ON "EntityAnalysisModelTtlCounter" USING btree ("ImportId");
```

## EntityAnalysisModelTtlCounter relationships

The EntityAnalysisModelTtlCounter table joins to these tables:

```text
"EntityAnalysisModelTtlCounter"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelTtlCounter"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelTtlCounter table:

```text
"CacheTtlCounter"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounter" not readable by dynamic SQL)
"CacheTtlCounterEntry"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one, "CacheTtlCounterEntry" not readable by dynamic SQL)
"EntityAnalysisModelTtlCounterVersion"."EntityAnalysisModelTtlCounterId" = "EntityAnalysisModelTtlCounter"."Id" (by name, many to zero or one)
```

The diagram of the EntityAnalysisModelTtlCounter table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheTtlCounter["CacheTtlCounter (not readable by dynamic SQL)"] {
        int EntityAnalysisModelTtlCounterId
    }
    CacheTtlCounterEntry["CacheTtlCounterEntry (not readable by dynamic SQL)"] {
        int EntityAnalysisModelTtlCounterId
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelTtlCounter {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelTtlCounterVersion {
        int EntityAnalysisModelTtlCounterId
    }
    Import {
        int Id PK
    }
    CacheTtlCounter }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name, not readable by dynamic SQL"
    CacheTtlCounterEntry }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelTtlCounter }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelTtlCounter }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelTtlCounterVersion }o..o| EntityAnalysisModelTtlCounter : "EntityAnalysisModelTtlCounterId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheTtlCounter", "CacheTtlCounterEntry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelTtlCounter code

The EntityAnalysisModelTtlCounter table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelTtlCounter` in `Jube.Data/Poco/EntityAnalysisModelTtlCounter.cs`.
