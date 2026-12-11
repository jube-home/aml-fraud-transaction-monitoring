---
layout: default
title: EnvironmentSettingVersion
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EnvironmentSettingVersion

The append only history of every change made to the override of a setting: one row per set and clear, with who made it and when. The (instance, key, version) triple is unique, which is what stops two landlords saving over each other silently.

The EnvironmentSettingVersion table is in the Platform area of the database schema and has 10 columns.

Dynamic SQL may not read the EnvironmentSettingVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EnvironmentSettingVersion columns

```sql
CREATE TABLE "EnvironmentSettingVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EnvironmentSettingId" integer NOT NULL,
    -- The setting row the change was made to, matching EnvironmentSetting.Id.
    "Instance" character varying(255) NOT NULL,
    -- The instance the change applied to.
    "Key" character varying(100) NOT NULL,
    -- The name of the setting the change applied to.
    "OverrideValue" character varying(4000),
    -- The override the setting took with this change; null when the change cleared the override.
    "Version" integer NOT NULL,
    -- The number of the change for this instance and key.
    "ActionId" smallint NOT NULL,
    -- Enumeration (EnvironmentSettingAction): 1 Set, an override was set; 2 Clear, the override was removed.
    "AllInstances" smallint DEFAULT (0) NOT NULL,
    -- 1 when the landlord applied the change to every instance that reports the key in one action, otherwise 0.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the change was made.
    "CreatedUser" character varying(450) NOT NULL,
    -- The landlord user who made the change.
    CONSTRAINT "PK_EnvironmentSettingVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EnvironmentSettingVersion_EnvironmentSettingId_EnvironmentSe" FOREIGN KEY ("EnvironmentSettingId") REFERENCES "EnvironmentSetting" ("Id")
);
COMMENT ON TABLE "EnvironmentSettingVersion" IS 'The append only history of every change made to the override of a setting: one row per set and clear, with who made it and when. The (instance, key, version) triple is unique, which is what stops two landlords saving over each other silently.';
```

## EnvironmentSettingVersion indexes

```sql
CREATE UNIQUE INDEX "UX_EnvironmentSettingVersion_Instance_Key_Version" ON "EnvironmentSettingVersion" USING btree ("Instance", "Key", "Version");
```

## EnvironmentSettingVersion relationships

The EnvironmentSettingVersion table joins to these tables:

```text
"EnvironmentSettingVersion"."EnvironmentSettingId" = "EnvironmentSetting"."Id" (declared, many to one, "EnvironmentSettingVersion" not readable by dynamic SQL, "EnvironmentSetting" not readable by dynamic SQL)
```

The diagram of the EnvironmentSettingVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EnvironmentSetting["EnvironmentSetting (not readable by dynamic SQL)"] {
        int Id PK
    }
    EnvironmentSettingVersion["EnvironmentSettingVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EnvironmentSettingId FK
    }
    EnvironmentSettingVersion }o--|| EnvironmentSetting : "EnvironmentSettingId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EnvironmentSetting", "EnvironmentSettingVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EnvironmentSettingVersion code

The EnvironmentSettingVersion table is mapped by the class `Jube.Data.Poco.EnvironmentSettingVersion` in `Jube.Data/Poco/EnvironmentSettingVersion.cs`.
