---
layout: default
title: DictionaryEvalExpression
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DictionaryEvalExpression

Named expressions available to the rule dictionary, with the compiled form and any compilation error. Static platform data rather than tenant configuration.

The DictionaryEvalExpression table is in the Models area of the database schema and has 6 columns.

Dynamic SQL may read the DictionaryEvalExpression table.

## DictionaryEvalExpression columns

```sql
CREATE TABLE "DictionaryEvalExpression" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Expression" text,
    "ResultTypeId" integer,
    "Compiled" smallint,
    "CompileError" text,
    CONSTRAINT "PK_DictionaryEvalExpression" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DictionaryEvalExpression" IS 'Named expressions available to the rule dictionary, with the compiled form and any compilation error. Static platform data rather than tenant configuration.';
```

## DictionaryEvalExpression indexes

The DictionaryEvalExpression table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## DictionaryEvalExpression relationships

The DictionaryEvalExpression table has no declared, mapped or by name relationships.

## DictionaryEvalExpression code

The DictionaryEvalExpression table is mapped by the class `Jube.Data.Poco.DictionaryEvalExpression` in `Jube.Data/Poco/DictionaryEvalExpression.cs`.
