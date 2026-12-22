---
layout: default
title: EntityAnalysisModelResponseElevationRangeVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelResponseElevationRangeVersion

The earlier state of an EntityAnalysisModelResponseElevationRange recorded each time it is updated or deleted; the live row is in EntityAnalysisModelResponseElevationRange.

The EntityAnalysisModelResponseElevationRangeVersion table is in the Models area of the database schema and has 39 columns.

Dynamic SQL may read the EntityAnalysisModelResponseElevationRangeVersion table.

## EntityAnalysisModelResponseElevationRangeVersion columns

EntityAnalysisModelResponseElevationRangeVersion: columns 1 to 20 of 39.

```sql
CREATE TABLE "EntityAnalysisModelResponseElevationRangeVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelResponseElevationRangeId" integer,
    -- The row this earlier state belongs to, matching EntityAnalysisModelResponseElevationRange.Id.
    "Guid" uuid,
    "EntityAnalysisModelId" integer,
    -- The model the range is registered against, matching EntityAnalysisModel.Id.
    "Name" text,
    "Minimum" integer,
    -- The lowest response elevation level, inclusive, that falls in this range. The receiving system expects an integer.
    "Maximum" integer,
    -- The highest response elevation level, inclusive, that falls in this range; equal to Minimum for a single level.
    "Decline" smallint,
    -- When 1 the outcome of reaching this range is a decline. A decline never holds, so Decline and Hold are never both 1.
    "Hold" smallint,
    -- When 1 the outcome of reaching this range is that the payment is held for review. Never 1 together with Decline.
    "Locked" smallint,
    "Active" smallint,
    "Content" text,
    -- Free text served in the response when this range is reached, for example the message to show the customer.
    "Redirect" text,
    -- A URL to redirect the user or advertising exchange to when this range is reached.
    "ForeColor" text,
    -- The fore colour, as hex, sent to the Activation Watcher and in the response when this range is reached.
    "BackColor" text,
    -- The back colour, as hex, sent to the Activation Watcher and in the response when this range is reached.
    "EnableHttpEndpoint" smallint,
    -- When 1 a web hook is called asynchronously when this range is reached.
    "HttpEndpoint" text,
    -- The web hook address called when the response elevation falls in the range.
    "HttpEndpointTypeId" smallint,
    -- The HTTP method of the web hook: 1 POST, 2 GET.
    "EnableNotification" smallint,
    -- When 1 a notification is sent asynchronously when this range is reached.
    "NotificationTypeId" smallint
    -- The notification channel: 1 Email, 2 SMS.
);
COMMENT ON TABLE "EntityAnalysisModelResponseElevationRangeVersion" IS 'The earlier state of an EntityAnalysisModelResponseElevationRange recorded each time it is updated or deleted; the live row is in EntityAnalysisModelResponseElevationRange.';
```

EntityAnalysisModelResponseElevationRangeVersion: columns 21 to 39 of 39.

```sql
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "NotificationDestination" text;
-- The email address or phone number the notification is sent to.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "NotificationSubject" text;
-- The subject of the notification, which may carry tokens replaced from the transaction.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "NotificationBody" text;
-- The body of the notification, which may carry tokens replaced from the transaction.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "CreatedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "Deleted" smallint;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "HttpEndpointHeaderName" text;
-- Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "HttpEndpointCredentialVariable" text;
-- Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Response Elevation Range carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelResponseElevationRange.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "HoldPeriodHours" integer;
-- Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "HoldPeriodInterval" text;
-- Unit of the hold period: h hours, d days. Read with HoldPeriodValue.
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD COLUMN "HoldPeriodValue" integer;
-- How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.
```

EntityAnalysisModelResponseElevationRangeVersion: constraints.

```sql
ALTER TABLE "EntityAnalysisModelResponseElevationRangeVersion" ADD CONSTRAINT "PK_EntityAnalysisModelResponseElevationRangeVersion" PRIMARY KEY ("Id");
```

## EntityAnalysisModelResponseElevationRangeVersion indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelResponseElevationRangeVersion_EntityAnaly" ON "EntityAnalysisModelResponseElevationRangeVersion" USING btree ("EntityAnalysisModelResponseElevationRangeId");
```

## EntityAnalysisModelResponseElevationRangeVersion relationships

The EntityAnalysisModelResponseElevationRangeVersion table joins to these tables:

```text
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelResponseElevationRangeId" = "EntityAnalysisModelResponseElevationRange"."Id" (by name, many to zero or one)
"EntityAnalysisModelResponseElevationRangeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

The diagram of the EntityAnalysisModelResponseElevationRangeVersion table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelResponseElevationRange {
        int Id PK
    }
    EntityAnalysisModelResponseElevationRangeVersion {
        int Id PK
        int EntityAnalysisModelResponseElevationRangeId
        int EntityAnalysisModelId
        int ImportId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelResponseElevationRangeVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name"
    EntityAnalysisModelResponseElevationRangeVersion }o..o| EntityAnalysisModelResponseElevationRange : "EntityAnalysisModelResponseElevationRangeId = Id, by name"
    EntityAnalysisModelResponseElevationRangeVersion }o..o| Import : "ImportId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelResponseElevationRangeVersion code

The EntityAnalysisModelResponseElevationRangeVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelResponseElevationRangeVersion` in `Jube.Data/Poco/EntityAnalysisModelResponseElevationRangeVersion.cs`.
