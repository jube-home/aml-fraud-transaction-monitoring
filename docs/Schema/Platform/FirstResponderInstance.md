---
layout: default
title: FirstResponderInstance
parent: Platform Tables
grand_parent: Database Schema
generated: schema-constitution
---

# FirstResponderInstance

One run of the first responder report: every deterministic platform check evaluated over a window of time, with only the checks that matched written to FirstResponderResult. Platform wide, for the landlord; it holds no tenant data.

The FirstResponderInstance table is in the Platform area of the database schema and has 27 columns.

Dynamic SQL may not read the FirstResponderInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## FirstResponderInstance columns

FirstResponderInstance: columns 1 to 14 of 27.

```sql
CREATE TABLE "FirstResponderInstance" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the run.
    "StatusId" smallint NOT NULL,
    -- Enumeration (FirstResponderInstanceStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.
    "WindowFromDate" timestamp without time zone NOT NULL,
    -- UTC. The start of the window the checks read.
    "WindowToDate" timestamp without time zone NOT NULL,
    -- UTC. The end of the window the checks read.
    "ContrastFromDate" timestamp without time zone NOT NULL,
    -- UTC. The start of the contrast window: the period the same checks are also evaluated over, so that a departure from it can be seen. By default the period of the same length immediately before the window.
    "ContrastToDate" timestamp without time zone NOT NULL,
    -- UTC. The end of the contrast window.
    "ChecksEvaluated" integer DEFAULT (0) NOT NULL,
    -- How many check evaluations were made, one per check and subject, whether or not they matched.
    "AlertCount" integer DEFAULT (0) NOT NULL,
    -- How many evaluations matched with severity Alert.
    "NoteCount" integer DEFAULT (0) NOT NULL,
    -- How many evaluations matched with severity Note.
    "NewAlertCount" integer DEFAULT (0) NOT NULL,
    -- How many of the alerts did not also match in the contrast window, so are new since it.
    "SourcesFailed" integer DEFAULT (0) NOT NULL,
    -- How many check sources could not be read. Each is also written as an alert result.
    "ResultsDropped" integer DEFAULT (0) NOT NULL,
    -- How many matching evaluations were not written because the run reached its cap on results.
    "CatalogueHash" character varying(64) NOT NULL
    -- SHA-256 of the check keys, comparisons and default thresholds that ran, so two runs can be known to have used the same catalogue.
);
COMMENT ON TABLE "FirstResponderInstance" IS 'One run of the first responder report: every deterministic platform check evaluated over a window of time, with only the checks that matched written to FirstResponderResult. Platform wide, for the landlord; it holds no tenant data.';
```

FirstResponderInstance: columns 15 to 27 of 27.

```sql
ALTER TABLE "FirstResponderInstance" ADD COLUMN "ThresholdHash" character varying(64);
-- SHA-256 of the threshold overrides in force when the run started, each check key with its override value and whether it was evaluated, so two runs can be known to have used the same overrides. Null when no override was in force and every check used its default.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "Progress" double precision DEFAULT (0) NOT NULL;
-- The share of check sources completed, from 0 to 1.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "Error" character varying(500);
-- A plain reason a failed run failed; never database text.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "CreatedUser" character varying(450) NOT NULL;
-- The landlord user who asked for the run.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "CreatedDate" timestamp without time zone NOT NULL;
-- UTC. When the run was asked for.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "StartedDate" timestamp without time zone;
-- UTC. When a node began the run. Null while it is pending.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "CompletedDate" timestamp without time zone;
-- UTC. When the run succeeded or failed. Null until then.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "HeartbeatDate" timestamp without time zone;
-- UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "ClaimedBy" character varying(450);
-- The node that claimed the run.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 1 when the run has been logically deleted, otherwise 0.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "DeletedDate" timestamp without time zone;
-- UTC. When the run was logically deleted.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "DeletedUser" character varying(450);
-- The user who logically deleted the run.
ALTER TABLE "FirstResponderInstance" ADD COLUMN "CancelRequested" smallint;
-- 1 when the user has asked the run to stop; the node running it stops within seconds and sets the status to Cancelled.
```

FirstResponderInstance: constraints.

```sql
ALTER TABLE "FirstResponderInstance" ADD CONSTRAINT "PK_FirstResponderInstance" PRIMARY KEY ("Id");
```

## FirstResponderInstance indexes

```sql
CREATE INDEX "IX_FirstResponderInstance_CreatedDate" ON "FirstResponderInstance" USING btree ("CreatedDate");
CREATE UNIQUE INDEX "IX_FirstResponderInstance_Guid" ON "FirstResponderInstance" USING btree ("Guid");
CREATE INDEX "IX_FirstResponderInstance_StatusId_CreatedDate" ON "FirstResponderInstance" USING btree ("StatusId", "CreatedDate");
```

## FirstResponderInstance relationships

These tables join to the FirstResponderInstance table:

```text
"FirstResponderResult"."FirstResponderInstanceId" = "FirstResponderInstance"."Id" (declared, many to one, "FirstResponderResult" not readable by dynamic SQL, "FirstResponderInstance" not readable by dynamic SQL)
```

The diagram of the FirstResponderInstance table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    FirstResponderInstance["FirstResponderInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    FirstResponderResult["FirstResponderResult (not readable by dynamic SQL)"] {
        bigint FirstResponderInstanceId FK
    }
    FirstResponderResult }o--|| FirstResponderInstance : "FirstResponderInstanceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "FirstResponderInstance", "FirstResponderResult". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## FirstResponderInstance code

The FirstResponderInstance table is mapped by the class `Jube.Data.Poco.FirstResponderInstance` in `Jube.Data/Poco/FirstResponderInstance.cs`.
