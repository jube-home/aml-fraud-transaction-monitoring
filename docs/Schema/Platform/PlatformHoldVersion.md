---
layout: default
title: PlatformHoldVersion
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PlatformHoldVersion

The append only history of every change made to the platform hold switch: one row per hold and per release, with who made it, when and why. The (platform hold, version) pair is unique, which is what stops two landlords saving over each other silently.

The PlatformHoldVersion table is in the Platform area of the database schema and has 7 columns.

Dynamic SQL may not read the PlatformHoldVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PlatformHoldVersion columns

```sql
CREATE TABLE "PlatformHoldVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "PlatformHoldId" integer NOT NULL,
    -- The switch row the change was made to, matching PlatformHold.Id.
    "Held" boolean NOT NULL,
    -- True when the change held the platform, false when it released it.
    "Reason" character varying(500),
    -- The reason given with the change. Null for a release made without one.
    "Version" integer NOT NULL,
    -- The number of the change.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the change was made.
    "CreatedUser" character varying(450) NOT NULL,
    -- The landlord user who made the change.
    CONSTRAINT "PK_PlatformHoldVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PlatformHoldVersion_PlatformHoldId_PlatformHold_Id" FOREIGN KEY ("PlatformHoldId") REFERENCES "PlatformHold" ("Id")
);
COMMENT ON TABLE "PlatformHoldVersion" IS 'The append only history of every change made to the platform hold switch: one row per hold and per release, with who made it, when and why. The (platform hold, version) pair is unique, which is what stops two landlords saving over each other silently.';
```

## PlatformHoldVersion indexes

```sql
CREATE UNIQUE INDEX "UX_PlatformHoldVersion_PlatformHoldId_Version" ON "PlatformHoldVersion" USING btree ("PlatformHoldId", "Version");
```

## PlatformHoldVersion relationships

The PlatformHoldVersion table joins to these tables:

```text
"PlatformHoldVersion"."PlatformHoldId" = "PlatformHold"."Id" (declared, many to one, "PlatformHoldVersion" not readable by dynamic SQL, "PlatformHold" not readable by dynamic SQL)
```

The diagram of the PlatformHoldVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PlatformHold["PlatformHold (not readable by dynamic SQL)"] {
        int Id PK
    }
    PlatformHoldVersion["PlatformHoldVersion (not readable by dynamic SQL)"] {
        int Id PK
        int PlatformHoldId FK
    }
    PlatformHoldVersion }o--|| PlatformHold : "PlatformHoldId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PlatformHold", "PlatformHoldVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PlatformHoldVersion code

The PlatformHoldVersion table is mapped by the class `Jube.Data.Poco.PlatformHoldVersion` in `Jube.Data/Poco/PlatformHoldVersion.cs`.
