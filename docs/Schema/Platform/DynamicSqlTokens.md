---
layout: default
title: DynamicSqlTokens
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DynamicSqlTokens

Configuration rows for the dynamic SQL table allow-list, naming a table and the permissions required to query it.

The DynamicSqlTokens table is in the Platform area of the database schema and has 6 columns.

Dynamic SQL may read the DynamicSqlTokens table.

## DynamicSqlTokens columns

```sql
CREATE TABLE "DynamicSqlTokens" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TableName" character varying(255) NOT NULL,
    "RequiredPermissions" integer[] NOT NULL,
    "Active" smallint DEFAULT (1) NOT NULL,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_DynamicSqlTokens" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DynamicSqlTokens" IS 'Configuration rows for the dynamic SQL table allow-list, naming a table and the permissions required to query it.';
```

## DynamicSqlTokens indexes

```sql
CREATE UNIQUE INDEX "IX_DynamicSqlTokens_TableName" ON "DynamicSqlTokens" USING btree ("TableName");
```

## DynamicSqlTokens relationships

The DynamicSqlTokens table has no declared, mapped or by name relationships.

## DynamicSqlTokens code

The DynamicSqlTokens table is mapped by the class `Jube.Data.Poco.DynamicSqlTokens` in `Jube.Data/Poco/DynamicSqlTokens.cs`.
