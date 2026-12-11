---
layout: default
title: EnvironmentSetting
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EnvironmentSetting

One setting of the platform as one running instance (one node, named by its host name) reports it, with the override a landlord has set for it centrally. Each instance writes a row for every setting when it starts and again whenever what it is running changes, so the table shows what every node is running. A node reads its own overrides on a timer and applies them to the running process; an override is applied after boot, so the value in the compose file or environment must also be changed before the next restart when it names something that no longer exists. The table holds no secrets: the value reported is always the value before any \[@Token@\] placeholder is replaced, so the placeholder is stored and never the secret it names. Nothing in this table is ever removed physically; clearing an override empties OverrideValue.

The EnvironmentSetting table is in the Platform area of the database schema and has 13 columns.

Dynamic SQL may not read the EnvironmentSetting table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EnvironmentSetting columns

```sql
CREATE TABLE "EnvironmentSetting" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the row.
    "Instance" character varying(255) NOT NULL,
    -- The instance that reports the setting: the host name of the node. Rows of an instance that has stopped remain, with the date it last reported.
    "Key" character varying(100) NOT NULL,
    -- The name of the setting, the same as its environment variable, such as ConnectionString or EnvironmentSettingRefreshSeconds. Only a registered setting is ever written.
    "Value" character varying(4000),
    -- What the instance is running, before any [@Token@] placeholder is replaced with the content of its secret file. Null when the setting has no value.
    "SourceId" smallint NOT NULL,
    -- Enumeration (EnvironmentSettingSource): 1 Default, the value in the code; 2 Environment variable, the value the process was started with; 3 Override, the value a landlord set in this table and the instance applied.
    "OverrideValue" character varying(4000),
    -- The value a landlord has asked this instance to run, replacing the environment variable. Null when there is no override.
    "ReportedDate" timestamp without time zone NOT NULL,
    -- UTC. When the instance last reported this row.
    "Version" integer DEFAULT (0) NOT NULL,
    -- The number of the latest change made to the override of this row, counting every set and clear. It does not change when the instance reports, so it is safe to use to stop two landlords saving over each other.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the instance first reported the setting.
    "CreatedUser" character varying(450) NOT NULL,
    -- Who created the row. Administrator for a row an instance reported itself.
    "UpdatedDate" timestamp without time zone,
    -- UTC. When the override was last changed.
    "UpdatedUser" character varying(450),
    -- The landlord user who last changed the override.
    CONSTRAINT "PK_EnvironmentSetting" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EnvironmentSetting" IS 'One setting of the platform as one running instance (one node, named by its host name) reports it, with the override a landlord has set for it centrally. Each instance writes a row for every setting when it starts and again whenever what it is running changes, so the table shows what every node is running. A node reads its own overrides on a timer and applies them to the running process; an override is applied after boot, so the value in the compose file or environment must also be changed before the next restart when it names something that no longer exists. The table holds no secrets: the value reported is always the value before any [@Token@] placeholder is replaced, so the placeholder is stored and never the secret it names. Nothing in this table is ever removed physically; clearing an override empties OverrideValue.';
```

## EnvironmentSetting indexes

```sql
CREATE UNIQUE INDEX "UX_EnvironmentSetting_Guid" ON "EnvironmentSetting" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_EnvironmentSetting_Instance_Key" ON "EnvironmentSetting" USING btree ("Instance", "Key");
```

## EnvironmentSetting relationships

These tables join to the EnvironmentSetting table:

```text
"EnvironmentSettingVersion"."EnvironmentSettingId" = "EnvironmentSetting"."Id" (declared, many to one, "EnvironmentSettingVersion" not readable by dynamic SQL, "EnvironmentSetting" not readable by dynamic SQL)
```

The diagram of the EnvironmentSetting table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EnvironmentSetting["EnvironmentSetting (not readable by dynamic SQL)"] {
        int Id PK
    }
    EnvironmentSettingVersion["EnvironmentSettingVersion (not readable by dynamic SQL)"] {
        int EnvironmentSettingId FK
    }
    EnvironmentSettingVersion }o--|| EnvironmentSetting : "EnvironmentSettingId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EnvironmentSetting", "EnvironmentSettingVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EnvironmentSetting code

The EnvironmentSetting table is mapped by the class `Jube.Data.Poco.EnvironmentSetting` in `Jube.Data/Poco/EnvironmentSetting.cs`.
