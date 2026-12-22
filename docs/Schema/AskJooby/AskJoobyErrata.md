---
layout: default
title: AskJoobyErrata
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyErrata

Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application. The rows here were copied into the first tenant when that table was created. Nothing reads this table any more and it is kept for one release so the record of what the instance was told survives.

The AskJoobyErrata table is in the Ask Jooby area of the database schema and has 6 columns.

Dynamic SQL may read the AskJoobyErrata table.

## AskJoobyErrata columns

```sql
CREATE TABLE "AskJoobyErrata" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Affects" character varying(255),
    -- The agent type this erratum is for, matched exactly against the agent's own system name such as model-admin. Null means every agent receives it.
    "Body" character varying(4000) NOT NULL,
    -- The erratum itself, written as plain prompt text addressed to the model: what is wrong, what to do instead, and anything it must not assume.
    "Active" boolean DEFAULT (true) NOT NULL,
    -- True while the erratum is still in force and is rendered into every agent's prompt; false once the underlying problem is fixed.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyErrata" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyErrata" IS 'Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application. The rows here were copied into the first tenant when that table was created. Nothing reads this table any more and it is kept for one release so the record of what the instance was told survives.';
```

## AskJoobyErrata indexes

The AskJoobyErrata table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## AskJoobyErrata relationships

The AskJoobyErrata table has no declared, mapped or by name relationships.

## AskJoobyErrata code

The AskJoobyErrata table is mapped by the class `Jube.Data.Poco.AskJoobyErrata` in `Jube.Data/Poco/AskJoobyErrata.cs`.
