---
layout: default
title: AskJoobySettingVersion
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobySettingVersion

The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored, so the history shows both the change and the reason for undoing it. The (tenant, key, version) triple is unique, which is what stops two administrators saving over each other silently.

The AskJoobySettingVersion table is in the Ask Jooby area of the database schema and has 14 columns.

Dynamic SQL may not read the AskJoobySettingVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobySettingVersion columns

```sql
CREATE TABLE "AskJoobySettingVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobySettingId" integer,
    -- The override row this change was made to. After a reset and a later new override these differ for the same key.
    "TenantRegistryId" integer,
    -- The tenant the change applied to, or null when it applied to every tenant.
    "Key" character varying(100) NOT NULL,
    -- The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.
    "Value" character varying(2000),
    -- The value the setting took with this change, null when the change was a reset to the default.
    "Version" integer NOT NULL,
    -- The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.
    "ActionId" smallint NOT NULL,
    -- 1 set a new value, 2 reset to the default, 3 revert to the value of an earlier version.
    "RevertedFromVersion" integer,
    -- For a revert, the version number whose value was restored. Null for any other action.
    "ChangeNote" character varying(500),
    -- The reason the administrator gave for the change, up to 500 characters. Optional.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.
    "DeletedDate" timestamp without time zone,
    -- When the override was reset, in UTC.
    "DeletedUser" character varying(255),
    -- The user who reset the override.
    CONSTRAINT "PK_AskJoobySettingVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobySettingVersion_AskJoobySettingId_AskJoobySetting_Id" FOREIGN KEY ("AskJoobySettingId") REFERENCES "AskJoobySetting" ("Id"),
    CONSTRAINT "FK_AskJoobySettingVersion_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobySettingVersion" IS 'The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored, so the history shows both the change and the reason for undoing it. The (tenant, key, version) triple is unique, which is what stops two administrators saving over each other silently.';
```

## AskJoobySettingVersion indexes

```sql
CREATE INDEX "IX_AskJoobySettingVersion_AskJoobySettingId_Version" ON "AskJoobySettingVersion" USING btree ("AskJoobySettingId", "Version" DESC);
CREATE INDEX "IX_AskJoobySettingVersion_TenantRegistryId" ON "AskJoobySettingVersion" USING btree ("TenantRegistryId");
CREATE UNIQUE INDEX "UX_AskJoobySettingVersion_Tenant_Key_Version" ON "AskJoobySettingVersion" USING btree ((COALESCE("TenantRegistryId", 0)), "Key", "Version") WHERE "Deleted" = 0;
```

## AskJoobySettingVersion relationships

The AskJoobySettingVersion table joins to these tables:

```text
"AskJoobySettingVersion"."AskJoobySettingId" = "AskJoobySetting"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "AskJoobySetting" not readable by dynamic SQL)
"AskJoobySettingVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "AskJoobySettingVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobySettingVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobySetting["AskJoobySetting (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobySettingVersion["AskJoobySettingVersion (not readable by dynamic SQL)"] {
        int Id PK
        int AskJoobySettingId FK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobySettingVersion }o--o| AskJoobySetting : "AskJoobySettingId = Id, declared, not readable by dynamic SQL"
    AskJoobySettingVersion }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobySetting", "AskJoobySettingVersion", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobySettingVersion code

The AskJoobySettingVersion table is mapped by the class `Jube.Data.Poco.AskJoobySettingVersion` in `Jube.Data/Poco/AskJoobySettingVersion.cs`.
