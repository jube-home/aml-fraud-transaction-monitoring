---
layout: default
title: UserPreference
parent: Security and Tenancy Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UserPreference

One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots. Each user reads and writes only their own rows, and a row is replaced in place when the setting is saved again.

The UserPreference table is in the Security and Tenancy area of the database schema and has 7 columns.

Dynamic SQL may not read the UserPreference table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UserPreference columns

```sql
CREATE TABLE "UserPreference" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identifier of the preference row.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the user belonged to when the preference was saved. A user never sees a preference saved under another tenant.
    "UserName" text NOT NULL,
    -- The name of the signed in user who owns the preference, assigned by the server and never taken from the request.
    "Key" text NOT NULL,
    -- The name of the setting. Only the keys the application knows are accepted, currently collapsedCards for the cards and form groups the user has collapsed, hotkeySlots for the commands pinned to keyboard slots and paletteRecents for the commands most recently run from the command palette.
    "Json" jsonb,
    -- The value of the setting as JSON, at most 20,000 characters. Postgres may reorder the keys of an object when it stores it.
    "CreatedDate" timestamp without time zone,
    -- When the preference was first saved, in UTC.
    "UpdatedDate" timestamp without time zone,
    -- When the preference was last saved, in UTC.
    CONSTRAINT "PK_UserPreference" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "UserPreference" IS 'One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots. Each user reads and writes only their own rows, and a row is replaced in place when the setting is saved again.';
```

## UserPreference indexes

```sql
CREATE UNIQUE INDEX "IX_UserPreference_TenantRegistryId_UserName_Key" ON "UserPreference" USING btree ("TenantRegistryId", "UserName", "Key");
```

## UserPreference relationships

The UserPreference table joins to these tables:

```text
"UserPreference"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "UserPreference" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the UserPreference table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UserPreference["UserPreference (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    UserPreference }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UserPreference". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UserPreference code

The UserPreference table is mapped by the class `Jube.Data.Poco.UserPreference` in `Jube.Data/Poco/UserPreference.cs`.
