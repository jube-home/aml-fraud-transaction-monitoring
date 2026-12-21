---
layout: default
title: Currency
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Currency

Reference list of currencies with a symbol and an exchange rate to the base currency. Static reference data, not tenant owned.

The Currency table is in the Platform area of the database schema and has 4 columns.

Dynamic SQL may read the Currency table.

## Currency columns

```sql
CREATE TABLE "Currency" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Symbol" text,
    "ExchangeRateToBaseCurrency" double precision,
    CONSTRAINT "PK_Currency" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "Currency" IS 'Reference list of currencies with a symbol and an exchange rate to the base currency. Static reference data, not tenant owned.';
```

## Currency indexes

The Currency table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## Currency relationships

The Currency table has no declared, mapped or by name relationships.

## Currency code

The Currency table is mapped by the class `Jube.Data.Poco.Currency` in `Jube.Data/Poco/Currency.cs`.
