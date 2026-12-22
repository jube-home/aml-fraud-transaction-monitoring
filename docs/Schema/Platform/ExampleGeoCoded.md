---
layout: default
title: ExampleGeoCoded
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExampleGeoCoded

Example data behind a shipped demonstration visualisation. Not operational data.

The ExampleGeoCoded table is in the Platform area of the database schema and has 5 columns.

Dynamic SQL may read the ExampleGeoCoded table.

## ExampleGeoCoded columns

```sql
CREATE TABLE "ExampleGeoCoded" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "City" text,
    "Sum" double precision,
    "Latitude" double precision,
    "Longitude" double precision,
    CONSTRAINT "PK_ExampleGeoCoded" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ExampleGeoCoded" IS 'Example data behind a shipped demonstration visualisation. Not operational data.';
```

## ExampleGeoCoded indexes

The ExampleGeoCoded table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## ExampleGeoCoded relationships

The ExampleGeoCoded table has no declared, mapped or by name relationships.

## ExampleGeoCoded code

The ExampleGeoCoded table is mapped by the class `Jube.Data.Poco.ExampleGeoCoded` in `Jube.Data/Poco/ExampleGeoCoded.cs`.
