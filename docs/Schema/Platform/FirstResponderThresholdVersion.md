---
layout: default
title: FirstResponderThresholdVersion
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# FirstResponderThresholdVersion

The append only history of every change made to the threshold of a first responder check: one row per set, reset and revert, with who made it, when, and the optional note they gave. The (key, version) pair is unique, which is what stops two landlords saving over each other silently.

The FirstResponderThresholdVersion table is in the Platform area of the database schema and has 11 columns.

Dynamic SQL may not read the FirstResponderThresholdVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## FirstResponderThresholdVersion columns

```sql
CREATE TABLE "FirstResponderThresholdVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "FirstResponderThresholdId" integer NOT NULL,
    -- The override row the change was made to, matching FirstResponderThreshold.Id. After a reset and a later new override these differ for the same key.
    "Key" character varying(200) NOT NULL,
    -- The key of the check the change applied to.
    "OverrideValue" double precision,
    -- The threshold the check took with this change; null when the change was a reset or only switched the check off.
    "Active" smallint NOT NULL,
    -- 1 when the check was left evaluated by this change, 0 when it was switched off.
    "Version" integer NOT NULL,
    -- The number of the change for this key.
    "ActionId" smallint NOT NULL,
    -- Enumeration (FirstResponderThresholdAction): 1 Set, an override was set; 2 Reset, the check went back to its default; 3 Revert, the override of an earlier version was restored.
    "RevertedFromVersion" integer,
    -- For a revert, the version number whose override was restored. Null for any other action.
    "ChangeNote" character varying(500),
    -- The reason the landlord gave for the change, up to 500 characters. Optional.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the change was made.
    "CreatedUser" character varying(450) NOT NULL,
    -- The landlord user who made the change.
    CONSTRAINT "PK_FirstResponderThresholdVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_FirstResponderThresholdVersion_FirstResponderThreshold" FOREIGN KEY ("FirstResponderThresholdId") REFERENCES "FirstResponderThreshold" ("Id")
);
COMMENT ON TABLE "FirstResponderThresholdVersion" IS 'The append only history of every change made to the threshold of a first responder check: one row per set, reset and revert, with who made it, when, and the optional note they gave. The (key, version) pair is unique, which is what stops two landlords saving over each other silently.';
```

## FirstResponderThresholdVersion indexes

```sql
CREATE UNIQUE INDEX "UX_FirstResponderThresholdVersion_Key_Version" ON "FirstResponderThresholdVersion" USING btree ("Key", "Version");
```

## FirstResponderThresholdVersion relationships

The FirstResponderThresholdVersion table joins to these tables:

```text
"FirstResponderThresholdVersion"."FirstResponderThresholdId" = "FirstResponderThreshold"."Id" (declared, many to one, "FirstResponderThresholdVersion" not readable by dynamic SQL, "FirstResponderThreshold" not readable by dynamic SQL)
```

The diagram of the FirstResponderThresholdVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    FirstResponderThreshold["FirstResponderThreshold (not readable by dynamic SQL)"] {
        int Id PK
    }
    FirstResponderThresholdVersion["FirstResponderThresholdVersion (not readable by dynamic SQL)"] {
        int Id PK
        int FirstResponderThresholdId FK
    }
    FirstResponderThresholdVersion }o--|| FirstResponderThreshold : "FirstResponderThresholdId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "FirstResponderThreshold", "FirstResponderThresholdVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## FirstResponderThresholdVersion code

The FirstResponderThresholdVersion table is mapped by the class `Jube.Data.Poco.FirstResponderThresholdVersion` in `Jube.Data/Poco/FirstResponderThresholdVersion.cs`.
