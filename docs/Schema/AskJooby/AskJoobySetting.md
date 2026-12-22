---
layout: default
title: AskJoobySetting
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobySetting

An override of one Ask Jooby setting, made in the application rather than in the environment. Each row applies to one tenant only. The value a turn uses is the tenant row, else an environment variable that was explicitly set, else the built in default. The meaning, range and default of each key are held in the code catalogue of settings, not in this table. Resetting a setting to its default logically deletes the row; nothing is removed physically.

The AskJoobySetting table is in the Ask Jooby area of the database schema and has 12 columns.

Dynamic SQL may not read the AskJoobySetting table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobySetting columns

```sql
CREATE TABLE "AskJoobySetting" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    -- The tenant the override applies to.
    "Key" character varying(100) NOT NULL,
    -- The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.
    "Value" character varying(2000) NOT NULL,
    -- The overriding value as invariant culture text: a whole number, a decimal with a full stop, or True or False. A value outside the range the catalogue allows is ignored and shown as invalid.
    "Version" integer NOT NULL,
    -- The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(255),
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the override is in force, 1 once it has been reset to the default. The application database role has no DELETE grant, so nothing in this table is ever removed physically.
    "DeletedDate" timestamp without time zone,
    -- When the override was reset, in UTC.
    "DeletedUser" character varying(255),
    -- The user who reset the override.
    CONSTRAINT "PK_AskJoobySetting" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobySetting_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobySetting" IS 'An override of one Ask Jooby setting, made in the application rather than in the environment. Each row applies to one tenant only. The value a turn uses is the tenant row, else an environment variable that was explicitly set, else the built in default. The meaning, range and default of each key are held in the code catalogue of settings, not in this table. Resetting a setting to its default logically deletes the row; nothing is removed physically.';
```

## AskJoobySetting indexes

```sql
CREATE INDEX "IX_AskJoobySetting_TenantRegistryId" ON "AskJoobySetting" USING btree ("TenantRegistryId");
CREATE UNIQUE INDEX "UX_AskJoobySetting_Tenant_Key" ON "AskJoobySetting" USING btree ((COALESCE("TenantRegistryId", 0)), "Key") WHERE "Deleted" = 0;
```

## AskJoobySetting relationships

The AskJoobySetting table joins to these tables:

```text
"AskJoobySetting"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySetting" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobySetting table:

```text
"AskJoobySettingVersion"."AskJoobySettingId" = "AskJoobySetting"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "AskJoobySetting" not readable by dynamic SQL)
```

The diagram of the AskJoobySetting table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobySetting["AskJoobySetting (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    AskJoobySettingVersion["AskJoobySettingVersion (not readable by dynamic SQL)"] {
        int AskJoobySettingId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobySetting }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AskJoobySettingVersion }o--o| AskJoobySetting : "AskJoobySettingId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobySetting", "AskJoobySettingVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobySetting code

The AskJoobySetting table is mapped by the class `Jube.Data.Poco.AskJoobySetting` in `Jube.Data/Poco/AskJoobySetting.cs`.
