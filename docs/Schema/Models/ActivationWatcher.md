---
layout: default
title: ActivationWatcher
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ActivationWatcher

Live feed of activations a model chose to publish for human watching. One row per activation on a rule with SendToActivationWatcher set, holding the entry key and its value, the rule summary, the elevation and the colours the user interface paints it with, plus the coordinates where the payload carried them. Written at invocation and sampled by EntityAnalysisModel.ActivationWatcherSample, so it is a visible sample of activity rather than a complete record; the complete record is Archive.

The ActivationWatcher table is in the Models area of the database schema and has 16 columns.

Dynamic SQL may read the ActivationWatcher table.

## ActivationWatcher columns

```sql
CREATE TABLE "ActivationWatcher" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Key" text NOT NULL,
    "KeyValue" text NOT NULL,
    "Longitude" double precision,
    "Latitude" double precision,
    "ActivationRuleSummary" text NOT NULL,
    "ResponseElevationContent" text NOT NULL,
    "ResponseElevation" double precision,
    "BackColor" text NOT NULL,
    "ForeColor" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "PreviousLatitude" double precision,
    -- Latitude of the previous location the engine saw for the same Key and KeyValue, taken from an in-memory record of every qualifying activation and not only those sampled into this table, so a journey can be drawn even when the earlier activation was not itself recorded. Null when the entity had no known previous location.
    "PreviousLongitude" double precision,
    -- Longitude of the previous location the engine saw for the same Key and KeyValue. Null when the entity had no known previous location.
    "PreviousCreatedDate" timestamp without time zone,
    -- UTC time the engine saw the entity at the previous location. With the previous and current coordinates and CreatedDate it gives the implied travel speed between the two. Null when the entity had no known previous location.
    "ResponseElevationName" text,
    -- The name of the response elevation range, from EntityAnalysisModelResponseElevationRange, that the ResponseElevation of the activation falls inside; null when it falls inside none.
    CONSTRAINT "PK_ActivationWatcher" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ActivationWatcher_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "ActivationWatcher" IS 'Live feed of activations a model chose to publish for human watching. One row per activation on a rule with SendToActivationWatcher set, holding the entry key and its value, the rule summary, the elevation and the colours the user interface paints it with, plus the coordinates where the payload carried them. Written at invocation and sampled by EntityAnalysisModel.ActivationWatcherSample, so it is a visible sample of activity rather than a complete record; the complete record is Archive.';
```

## ActivationWatcher indexes

```sql
CREATE INDEX "IX_ActivationWatcher_CreatedDate_Key_KeyValue" ON "ActivationWatcher" USING btree ("CreatedDate" DESC, "Key", "KeyValue");
CREATE INDEX "IX_ActivationWatcher_CreatedDate_ResponseElevation" ON "ActivationWatcher" USING btree ("CreatedDate" DESC, "ResponseElevation" DESC);
CREATE INDEX "IX_ActivationWatcher_TenantRegistryId" ON "ActivationWatcher" USING btree ("TenantRegistryId");
```

## ActivationWatcher relationships

The ActivationWatcher table joins to these tables:

```text
"ActivationWatcher"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ActivationWatcher table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ActivationWatcher {
        int Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ActivationWatcher }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ActivationWatcher code

The ActivationWatcher table is mapped by the class `Jube.Data.Poco.ActivationWatcher` in `Jube.Data/Poco/ActivationWatcher.cs`.
