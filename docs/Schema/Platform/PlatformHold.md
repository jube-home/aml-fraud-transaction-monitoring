---
layout: default
title: PlatformHold
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PlatformHold

The platform hold switch: always exactly one row. While Held is true every node parks the transaction flow and every looping task at its next pause point, so that the database or the cache can be migrated underneath a running platform without losing a transaction. Pages and calls to the application programming interface other than those needed to release the hold are turned away with a maintenance response. The row is read by every node on a short timer and once at boot, so it is the one place the switch lives. Nothing in this table is ever removed physically.

The PlatformHold table is in the Platform area of the database schema and has 9 columns.

Dynamic SQL may not read the PlatformHold table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PlatformHold columns

```sql
CREATE TABLE "PlatformHold" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the row.
    "Held" boolean DEFAULT (false) NOT NULL,
    -- True while the platform is held. False when it is running as normal.
    "Reason" character varying(500),
    -- Why the platform was held, written by the landlord who held it. Required when Held is set to true. Kept when the hold is released, so the row shows the reason for the latest hold.
    "Version" integer DEFAULT (0) NOT NULL,
    -- The number of the latest change made to the switch, counting every hold and release. It is the guard that stops two landlords saving over each other.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the row was created, by the migration.
    "CreatedUser" character varying(450) NOT NULL,
    -- Who created the row. Administrator, as the migration made it.
    "UpdatedDate" timestamp without time zone,
    -- UTC. When the switch was last changed.
    "UpdatedUser" character varying(450),
    -- The landlord user who last changed the switch.
    CONSTRAINT "PK_PlatformHold" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PlatformHold" IS 'The platform hold switch: always exactly one row. While Held is true every node parks the transaction flow and every looping task at its next pause point, so that the database or the cache can be migrated underneath a running platform without losing a transaction. Pages and calls to the application programming interface other than those needed to release the hold are turned away with a maintenance response. The row is read by every node on a short timer and once at boot, so it is the one place the switch lives. Nothing in this table is ever removed physically.';
```

## PlatformHold indexes

```sql
CREATE UNIQUE INDEX "UX_PlatformHold_Guid" ON "PlatformHold" USING btree ("Guid");
```

## PlatformHold relationships

These tables join to the PlatformHold table:

```text
"PlatformHoldVersion"."PlatformHoldId" = "PlatformHold"."Id" (declared, many to one, "PlatformHoldVersion" not readable by dynamic SQL, "PlatformHold" not readable by dynamic SQL)
```

The diagram of the PlatformHold table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PlatformHold["PlatformHold (not readable by dynamic SQL)"] {
        int Id PK
    }
    PlatformHoldVersion["PlatformHoldVersion (not readable by dynamic SQL)"] {
        int PlatformHoldId FK
    }
    PlatformHoldVersion }o--|| PlatformHold : "PlatformHoldId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PlatformHold", "PlatformHoldVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PlatformHold code

The PlatformHold table is mapped by the class `Jube.Data.Poco.PlatformHold` in `Jube.Data/Poco/PlatformHold.cs`.
