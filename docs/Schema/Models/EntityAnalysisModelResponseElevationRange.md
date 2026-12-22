---
layout: default
title: EntityAnalysisModelResponseElevationRange
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelResponseElevationRange

A band of response elevation levels defined under a model. An activation rule may only elevate the response to a level that falls inside an active range of its model, and the highest level reached by a transaction resolves to exactly one range, which says whether the outcome is a decline or a hold and carries the asynchronous web hook and notification fired for it. Ranges of one model must not overlap. A single level is a range whose Minimum and Maximum are equal.

The EntityAnalysisModelResponseElevationRange table is in the Models area of the database schema and has 38 columns.

Dynamic SQL may read the EntityAnalysisModelResponseElevationRange table.

## EntityAnalysisModelResponseElevationRange columns

EntityAnalysisModelResponseElevationRange: columns 1 to 19 of 38.

```sql
CREATE TABLE "EntityAnalysisModelResponseElevationRange" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
COMMENT ON TABLE "EntityAnalysisModelResponseElevationRange" IS 'A band of response elevation levels defined under a model. An activation rule may only elevate the response to a level that falls inside an active range of its model, and the highest level reached by a transaction resolves to exactly one range, which says whether the outcome is a decline or a hold and carries the asynchronous web hook and notification fired for it. Ranges of one model must not overlap. A single level is a range whose Minimum and Maximum are equal.';
```

EntityAnalysisModelResponseElevationRange: columns 20 to 38 of 38.

```sql
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "NotificationDestination" text;
-- The email address or phone number the notification is sent to.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "NotificationSubject" text;
-- The subject of the notification, which may carry tokens replaced from the transaction.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "NotificationBody" text;
-- The body of the notification, which may carry tokens replaced from the transaction.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "CreatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "CreatedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "UpdatedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "UpdatedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "Deleted" smallint;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "DeletedUser" text;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "Version" integer;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "InheritedId" integer;
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "ImportId" integer;
-- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "HttpEndpointHeaderName" text;
-- Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "HttpEndpointCredentialVariable" text;
-- Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Response Elevation Range is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "HoldPeriodHours" integer;
-- Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "HoldPeriodInterval" text;
-- Unit of the hold period: h hours, d days. Read with HoldPeriodValue.
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD COLUMN "HoldPeriodValue" integer;
-- How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.
```

EntityAnalysisModelResponseElevationRange: constraints.

```sql
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD CONSTRAINT "PK_EntityAnalysisModelResponseElevationRange" PRIMARY KEY ("Id");
ALTER TABLE "EntityAnalysisModelResponseElevationRange" ADD CONSTRAINT "FK_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
```

## EntityAnalysisModelResponseElevationRange indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode" ON "EntityAnalysisModelResponseElevationRange" USING btree ("EntityAnalysisModelId", "Deleted");
```

## EntityAnalysisModelResponseElevationRange relationships

The EntityAnalysisModelResponseElevationRange table joins to these tables:

```text
"EntityAnalysisModelResponseElevationRange"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelResponseElevationRange"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

These tables join to the EntityAnalysisModelResponseElevationRange table:

```text
"EntityAnalysisModelResponseElevationRangeVersion"."EntityAnalysisModelResponseElevationRangeId" = "EntityAnalysisModelResponseElevationRange"."Id" (by name, many to zero or one)
```

The diagram of the EntityAnalysisModelResponseElevationRange table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelResponseElevationRange {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId
    }
    EntityAnalysisModelResponseElevationRangeVersion {
        int EntityAnalysisModelResponseElevationRangeId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelResponseElevationRange }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelResponseElevationRange }o..o| Import : "ImportId = Id, by name"
    EntityAnalysisModelResponseElevationRangeVersion }o..o| EntityAnalysisModelResponseElevationRange : "EntityAnalysisModelResponseElevationRangeId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelResponseElevationRange code

The EntityAnalysisModelResponseElevationRange table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelResponseElevationRange` in `Jube.Data/Poco/EntityAnalysisModelResponseElevationRange.cs`.
