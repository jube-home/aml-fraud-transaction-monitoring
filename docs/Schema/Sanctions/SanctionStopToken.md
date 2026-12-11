---
layout: default
title: SanctionStopToken
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionStopToken

Tokens ignored when matching sanction strings, such as corporate suffixes, grouped by category.

The SanctionStopToken table is in the Sanctions area of the database schema and has 3 columns.

Dynamic SQL may read the SanctionStopToken table.

## SanctionStopToken columns

```sql
CREATE TABLE "SanctionStopToken" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Token" character varying(64) NOT NULL,
    "CategoryId" integer NOT NULL,
    CONSTRAINT "PK_SanctionStopToken" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SanctionStopToken" IS 'Tokens ignored when matching sanction strings, such as corporate suffixes, grouped by category.';
```

## SanctionStopToken indexes

```sql
CREATE UNIQUE INDEX "IX_SanctionStopToken_Token" ON "SanctionStopToken" USING btree ("Token");
```

## SanctionStopToken relationships

The SanctionStopToken table has no declared, mapped or by name relationships.

## SanctionStopToken code

The SanctionStopToken table is mapped by the class `Jube.Data.Poco.SanctionStopToken` in `Jube.Data/Poco/SanctionStopToken.cs`.
