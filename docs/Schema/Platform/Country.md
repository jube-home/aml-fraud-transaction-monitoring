---
layout: default
title: Country
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Country

Reference list of countries with their ISO codes and a representative coordinate. Static reference data, not tenant owned.

The Country table is in the Platform area of the database schema and has 7 columns.

Dynamic SQL may read the Country table.

## Country columns

```sql
CREATE TABLE "Country" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Alpha2" text,
    "Alpha3" text,
    "Numeric" integer,
    "Latitude" text,
    "Longitude" text,
    CONSTRAINT "PK_Country" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "Country" IS 'Reference list of countries with their ISO codes and a representative coordinate. Static reference data, not tenant owned.';
```

## Country indexes

The Country table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## Country relationships

The Country table has no declared, mapped or by name relationships.

## Country code

The Country table is mapped by the class `Jube.Data.Poco.Country` in `Jube.Data/Poco/Country.cs`.
