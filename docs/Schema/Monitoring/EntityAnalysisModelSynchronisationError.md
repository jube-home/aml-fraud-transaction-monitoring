---
layout: default
title: EntityAnalysisModelSynchronisationError
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSynchronisationError

Errors raised while an engine was synchronising its configuration, by step.

The EntityAnalysisModelSynchronisationError table is in the Monitoring area of the database schema and has 4 columns.

Dynamic SQL may not read the EntityAnalysisModelSynchronisationError table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelSynchronisationError columns

```sql
CREATE TABLE "EntityAnalysisModelSynchronisationError" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SynchronisationStepId" integer,
    "ErrorMessage" text,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelSynchronisationError" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSynchronisationError" IS 'Errors raised while an engine was synchronising its configuration, by step.';
```

## EntityAnalysisModelSynchronisationError indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSynchronisationError_CreatedDate" ON "EntityAnalysisModelSynchronisationError" USING btree ("CreatedDate");
```

## EntityAnalysisModelSynchronisationError relationships

The EntityAnalysisModelSynchronisationError table has no declared, mapped or by name relationships.

## EntityAnalysisModelSynchronisationError code

The EntityAnalysisModelSynchronisationError table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSynchronisationError` in `Jube.Data/Poco/EntityAnalysisModelSynchronisationError.cs`.
