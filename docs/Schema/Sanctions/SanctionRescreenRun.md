---
layout: default
title: SanctionRescreenRun
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionRescreenRun

One pass of the rescreen that checks names already screened in recent transactions against the sanction entries added or revived by a list import. UpToImportId is the watermark: entries from imports up to it have been rescreened.

The SanctionRescreenRun table is in the Sanctions area of the database schema and has 8 columns.

Dynamic SQL may not read the SanctionRescreenRun table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SanctionRescreenRun columns

```sql
CREATE TABLE "SanctionRescreenRun" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "UpToImportId" integer NOT NULL,
    -- The watermark of the run: sanction entries from list imports up to this one have been rescreened.
    "StartDate" timestamp without time zone NOT NULL,
    -- When the run began (UTC).
    "EndDate" timestamp without time zone,
    -- When the run finished (UTC). Null while it is running or when it did not finish.
    "ChecksScreened" integer DEFAULT (0) NOT NULL,
    -- Number of name against entry comparisons the run made.
    "NamesScreened" integer DEFAULT (0) NOT NULL,
    -- Number of distinct earlier screened names the run checked.
    "EntriesConsidered" integer DEFAULT (0) NOT NULL,
    -- Number of new or revived sanction entries the run screened against.
    "Hits" integer DEFAULT (0) NOT NULL,
    -- Number of hits the run recorded.
    CONSTRAINT "PK_SanctionRescreenRun" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SanctionRescreenRun" IS 'One pass of the rescreen that checks names already screened in recent transactions against the sanction entries added or revived by a list import. UpToImportId is the watermark: entries from imports up to it have been rescreened.';
```

## SanctionRescreenRun indexes

```sql
CREATE INDEX "IX_SanctionRescreenRun_StartDate" ON "SanctionRescreenRun" USING btree ("StartDate");
```

## SanctionRescreenRun relationships

The SanctionRescreenRun table has no declared, mapped or by name relationships.

## SanctionRescreenRun code

The SanctionRescreenRun table is mapped by the class `Jube.Data.Poco.SanctionRescreenRun` in `Jube.Data/Poco/SanctionRescreenRun.cs`.
