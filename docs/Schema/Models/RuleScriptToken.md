---
layout: default
title: RuleScriptToken
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# RuleScriptToken

Tokens recognised by the rule script language. Static platform data.

The RuleScriptToken table is in the Models area of the database schema and has 2 columns.

Dynamic SQL may read the RuleScriptToken table.

## RuleScriptToken columns

```sql
CREATE TABLE "RuleScriptToken" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Token" text,
    CONSTRAINT "PK_RuleScriptToken" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "RuleScriptToken" IS 'Tokens recognised by the rule script language. Static platform data.';
```

## RuleScriptToken indexes

The RuleScriptToken table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## RuleScriptToken relationships

The RuleScriptToken table has no declared, mapped or by name relationships.

## RuleScriptToken code

The RuleScriptToken table is mapped by the class `Jube.Data.Poco.RuleScriptToken` in `Jube.Data/Poco/RuleScriptToken.cs`.
