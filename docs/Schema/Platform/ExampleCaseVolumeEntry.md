---
layout: default
title: ExampleCaseVolumeEntry
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExampleCaseVolumeEntry

Example data behind a shipped demonstration visualisation. Not operational data.

The ExampleCaseVolumeEntry table is in the Platform area of the database schema and has 4 columns.

Dynamic SQL may read the ExampleCaseVolumeEntry table.

## ExampleCaseVolumeEntry columns

```sql
CREATE TABLE "ExampleCaseVolumeEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ActivationRuleName" text,
    "Frequency" integer,
    "PercentageContribution" double precision,
    CONSTRAINT "PK_ExampleCaseVolumeEntry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ExampleCaseVolumeEntry" IS 'Example data behind a shipped demonstration visualisation. Not operational data.';
```

## ExampleCaseVolumeEntry indexes

The ExampleCaseVolumeEntry table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## ExampleCaseVolumeEntry relationships

The ExampleCaseVolumeEntry table has no declared, mapped or by name relationships.

## ExampleCaseVolumeEntry code

The ExampleCaseVolumeEntry table is mapped by the class `Jube.Data.Poco.ExampleCaseVolumeEntry` in `Jube.Data/Poco/ExampleCaseVolumeEntry.cs`.
