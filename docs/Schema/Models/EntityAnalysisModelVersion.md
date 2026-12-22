---
layout: default
title: EntityAnalysisModelVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelVersion

Audit history for EntityAnalysisModel. On update the superseded EntityAnalysisModel row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelId points back at the live row. See EntityAnalysisModel for what the columns mean.

The EntityAnalysisModelVersion table is in the Models area of the database schema and has 53 columns.

Dynamic SQL may read the EntityAnalysisModelVersion table.

## EntityAnalysisModelVersion columns

EntityAnalysisModelVersion: columns 1 to 18 of 53.

```sql
CREATE TABLE "EntityAnalysisModelVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "Guid" uuid,
    "EntryXPath" text,
    "ReferenceDateXPath" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "EntryName" text,
    "ReferenceDateName" text,
    "TenantRegistryId" integer
);
COMMENT ON TABLE "EntityAnalysisModelVersion" IS 'Audit history for EntityAnalysisModel. On update the superseded EntityAnalysisModel row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelId points back at the live row. See EntityAnalysisModel for what the columns mean.';
```

EntityAnalysisModelVersion: columns 19 to 36 of 53.

```sql
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "CacheFetchLimit" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "ReferenceDatePayloadLocationTypeId" smallint;
-- Where the transaction's reference date comes from. 1=Body, read from the payload at ReferenceDateXPath; 3=Now, the time of invocation, in which case ReferenceDateXPath is not used.
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxResponseElevation" double precision;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxResponseElevationInterval" text;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxResponseElevationValue" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxResponseElevationThreshold" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxActivationWatcherInterval" text;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxActivationWatcherValue" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "MaxActivationWatcherThreshold" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "ActivationWatcherSample" double precision;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "PromoteActivationArchive" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableCache" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableTtlCounter" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableRdbmsArchive" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableSanctionCache" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableActivationWatcher" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableResponseElevationLimit" smallint;
```

EntityAnalysisModelVersion: columns 37 to 53 of 53.

```sql
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableImplicitAsync" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "ImplicitAsyncTimeoutMilliseconds" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableTrace" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "LogsWarnThresholdMilliseconds" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableLogsInResponse" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableSampling" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "SamplePercentage" double precision;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableLogsInfo" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableLogsWarnThreshold" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableLogs" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnablePayloadJObject" smallint;
-- The EnablePayloadJObject switch of the earlier version of the model.
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "CacheTtlInterval" text;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "CacheTtlIntervalValue" integer;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EnableActivationArchive" smallint;
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "EntryPayloadLocationTypeId" smallint;
-- The payload format of the earlier version of the model.
ALTER TABLE "EntityAnalysisModelVersion" ADD COLUMN "ApprovalRequirements" text;
-- The approval requirement the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.
```

EntityAnalysisModelVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelVersion" ADD CONSTRAINT "PK_EntityAnalysisModelVersion" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelVersion" ADD CONSTRAINT "FK_EntityAnalysisModelVersion_EntityAnalysisModelId_EntityAnaly" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
```

## EntityAnalysisModelVersion indexes

The EntityAnalysisModelVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelVersion relationships

The EntityAnalysisModelVersion table joins to these tables:

```text
"EntityAnalysisModelVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelVersion {
        int Id PK
        int EntityAnalysisModelId FK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelVersion code

The EntityAnalysisModelVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelVersion` in `Jube.Data/Poco/EntityAnalysisModelVersion.cs`.
