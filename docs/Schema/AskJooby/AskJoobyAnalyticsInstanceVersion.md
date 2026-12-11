---
layout: default
title: AskJoobyAnalyticsInstanceVersion
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAnalyticsInstanceVersion

The AskJoobyAnalyticsInstanceVersion table has no description on its mapped class.

The AskJoobyAnalyticsInstanceVersion table is in the Ask Jooby area of the database schema and has 18 columns.

Dynamic SQL may read the AskJoobyAnalyticsInstanceVersion table.

## AskJoobyAnalyticsInstanceVersion columns

```sql
CREATE TABLE "AskJoobyAnalyticsInstanceVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Guid" uuid,
    "TenantRegistryId" integer,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" smallint,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "Version" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Description" character varying(500),
    -- The Description the Ask Jooby Analytics Instance carried at the moment this superseded version was copied out of the live row in AskJoobyAnalyticsInstance.
    "MonitoringThreshold" double precision,
    -- The monitoring threshold of this version.
    CONSTRAINT "PK_AskJoobyAnalyticsInstanceVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyAnalyticsInstanceVersion_AskJoobyAnalyticsInstance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id")
);
```

## AskJoobyAnalyticsInstanceVersion indexes

```sql
CREATE INDEX "IX_AskJoobyAnalyticsInstanceVersion_InstanceId" ON "AskJoobyAnalyticsInstanceVersion" USING btree ("AskJoobyAnalyticsInstanceId");
```

## AskJoobyAnalyticsInstanceVersion relationships

The AskJoobyAnalyticsInstanceVersion table joins to these tables:

```text
"AskJoobyAnalyticsInstanceVersion"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"AskJoobyAnalyticsInstanceVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyAnalyticsInstanceVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    AskJoobyAnalyticsInstanceVersion {
        int Id PK
        int AskJoobyAnalyticsInstanceId FK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyAnalyticsInstanceVersion }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AskJoobyAnalyticsInstanceVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    AskJoobyAnalyticsInstanceVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyAnalyticsInstanceVersion code

The AskJoobyAnalyticsInstanceVersion table is mapped by the class `Jube.Data.Poco.AskJoobyAnalyticsInstanceVersion` in `Jube.Data/Poco/AskJoobyAnalyticsInstanceVersion.cs`.
