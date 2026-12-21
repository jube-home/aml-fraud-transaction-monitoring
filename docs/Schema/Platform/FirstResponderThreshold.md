---
layout: default
title: FirstResponderThreshold
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# FirstResponderThreshold

An override a landlord has made to one check of the first responder catalogue, for the whole installation. A row exists only for a check that has been overridden; a check with no live row uses the threshold in the code catalogue. The meaning, comparison, unit and default threshold of each key are held in the code catalogue, not in this table. Resetting a check to its default logically deletes the row; nothing is removed physically.

The FirstResponderThreshold table is in the Platform area of the database schema and has 13 columns.

Dynamic SQL may not read the FirstResponderThreshold table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## FirstResponderThreshold columns

```sql
CREATE TABLE "FirstResponderThreshold" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the row.
    "Key" character varying(200) NOT NULL,
    -- The stable key of the check in the code catalogue, for example Runtime.CpuShare, matching FirstResponderResult.CheckKey. A key the catalogue no longer knows is ignored.
    "OverrideValue" double precision,
    -- The threshold a landlord has asked the check to use instead of the default in the code, in the unit of the check. Null when the override only switches the check off.
    "Active" smallint DEFAULT (1) NOT NULL,
    -- 1 when the check is evaluated; 0 when a landlord has switched it off, so it is never compared and never matches.
    "Version" integer DEFAULT (0) NOT NULL,
    -- The number of the latest change made to this check, counting every set, reset and revert. It continues to increase after a reset, and is what stops two landlords saving over each other.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the override was first made.
    "CreatedUser" character varying(450) NOT NULL,
    -- The landlord user who first made the override.
    "UpdatedDate" timestamp without time zone,
    -- UTC. When the override was last changed.
    "UpdatedUser" character varying(450),
    -- The landlord user who last changed the override.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 for a live override; 1 once it has been reset to the default.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the override was reset.
    "DeletedUser" character varying(450),
    -- The landlord user who reset the override.
    CONSTRAINT "PK_FirstResponderThreshold" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "FirstResponderThreshold" IS 'An override a landlord has made to one check of the first responder catalogue, for the whole installation. A row exists only for a check that has been overridden; a check with no live row uses the threshold in the code catalogue. The meaning, comparison, unit and default threshold of each key are held in the code catalogue, not in this table. Resetting a check to its default logically deletes the row; nothing is removed physically.';
```

## FirstResponderThreshold indexes

```sql
CREATE UNIQUE INDEX "UX_FirstResponderThreshold_Guid" ON "FirstResponderThreshold" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_FirstResponderThreshold_Key" ON "FirstResponderThreshold" USING btree ("Key") WHERE "Deleted" = 0;
```

## FirstResponderThreshold relationships

These tables join to the FirstResponderThreshold table:

```text
"FirstResponderThresholdVersion"."FirstResponderThresholdId" = "FirstResponderThreshold"."Id" (declared, many to one, "FirstResponderThresholdVersion" not readable by dynamic SQL, "FirstResponderThreshold" not readable by dynamic SQL)
```

The diagram of the FirstResponderThreshold table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    FirstResponderThreshold["FirstResponderThreshold (not readable by dynamic SQL)"] {
        int Id PK
    }
    FirstResponderThresholdVersion["FirstResponderThresholdVersion (not readable by dynamic SQL)"] {
        int FirstResponderThresholdId FK
    }
    FirstResponderThresholdVersion }o--|| FirstResponderThreshold : "FirstResponderThresholdId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "FirstResponderThreshold", "FirstResponderThresholdVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## FirstResponderThreshold code

The FirstResponderThreshold table is mapped by the class `Jube.Data.Poco.FirstResponderThreshold` in `Jube.Data/Poco/FirstResponderThreshold.cs`.
