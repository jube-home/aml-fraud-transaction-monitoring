---
layout: default
title: CaseKeyJournalTagJob
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseKeyJournalTagJob

A request to add Tags to, and remove Tags from, every transaction that matches a view of the Case Key Journal, which is more than the journal shows at once. The jobs server works through the matching transactions in batches as the user who asked, so tenant, workflow, case lock and allowed Tag checks all apply, and records progress here so that the journal can show it. An undo is a job of its own that restores the Tags each changed transaction had, recorded in CaseKeyJournalTagJobRow.

The CaseKeyJournalTagJob table is in the Cases area of the database schema and has 28 columns.

Dynamic SQL may not read the CaseKeyJournalTagJob table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseKeyJournalTagJob columns

CaseKeyJournalTagJob: columns 1 to 14 of 28.

```sql
CREATE TABLE "CaseKeyJournalTagJob" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the job.
    "Guid" uuid NOT NULL,
    -- Public identity of the job, used to follow its progress.
    "CaseWorkflowGuid" uuid NOT NULL,
    -- The Case Workflow whose model scored the transactions.
    "RequestedUser" text NOT NULL,
    -- The user who asked, and as whom the job runs.
    "KindId" smallint NOT NULL,
    -- 1 Tag (apply the Tags to add and remove), 2 Undo (restore the Tags recorded by the job named in UndoOfGuid).
    "StateId" smallint NOT NULL,
    -- 1 Queued, 2 Running, 3 Done, 4 Failed (see Error), 5 Cancelled.
    "CaseKey" text NOT NULL,
    -- The payload field of the journal view the job was started from, such as AccountId.
    "KeyValue" text NOT NULL,
    -- The value of that field the view was for.
    "FromDate" timestamp without time zone NOT NULL,
    -- Start of the window of the view (UTC).
    "ToDate" timestamp without time zone NOT NULL,
    -- End of the window of the view (UTC).
    "ActivationsOnly" smallint DEFAULT (0) NOT NULL,
    -- 1 when the view showed only transactions that raised an activation.
    "ResponseElevation" double precision DEFAULT (0) NOT NULL,
    -- The least response elevation the view showed.
    "MergeJson" text,
    -- The extra merged keys of the view, as a JSON array of objects with a key and a value, or null.
    "AddJson" text
    -- The Tag names to add, as a JSON array, or null.
);
COMMENT ON TABLE "CaseKeyJournalTagJob" IS 'A request to add Tags to, and remove Tags from, every transaction that matches a view of the Case Key Journal, which is more than the journal shows at once. The jobs server works through the matching transactions in batches as the user who asked, so tenant, workflow, case lock and allowed Tag checks all apply, and records progress here so that the journal can show it. An undo is a job of its own that restores the Tags each changed transaction had, recorded in CaseKeyJournalTagJobRow.';
```

CaseKeyJournalTagJob: columns 15 to 28 of 28.

```sql
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "RemoveJson" text;
-- The Tag names to remove, as a JSON array, or null.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "UndoOfGuid" uuid;
-- For an undo, the job whose changes it reverses.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Total" integer DEFAULT (0) NOT NULL;
-- How many transactions matched when the job started.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Processed" integer DEFAULT (0) NOT NULL;
-- How many of them have been handled so far.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Changed" integer DEFAULT (0) NOT NULL;
-- How many had their Tags changed.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Skipped" integer DEFAULT (0) NOT NULL;
-- How many were left alone because they are not in the workflow's model any more.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Locked" integer DEFAULT (0) NOT NULL;
-- How many were left alone because their case is locked to another user.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "CancelRequested" smallint DEFAULT (0) NOT NULL;
-- 1 once the user has asked for the job to stop; it stops at the end of the batch in hand.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "Error" text;
-- Why a failed job failed, null otherwise.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "CreatedDate" timestamp without time zone NOT NULL;
-- When the job was asked for (UTC).
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "StartedDate" timestamp without time zone;
-- When the jobs server took the job up (UTC).
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "HeartbeatDate" timestamp without time zone;
-- When the jobs server last reported progress (UTC). A running job that has not for ten minutes is taken up again by another node.
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "FinishedDate" timestamp without time zone;
-- When the job reached Done, Failed or Cancelled (UTC).
ALTER TABLE "CaseKeyJournalTagJob" ADD COLUMN "FilterJson" text;
-- The filter on the Archive the user had on when they asked to tag everything matching, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. It is compiled again against the model's fields when the job runs. Null when there was no filter. Only transactions that match it are tagged.
```

CaseKeyJournalTagJob: constraints.

```sql
ALTER TABLE "CaseKeyJournalTagJob" ADD CONSTRAINT "PK_CaseKeyJournalTagJob" PRIMARY KEY ("Id");
```

## CaseKeyJournalTagJob indexes

```sql
CREATE INDEX "IX_CaseKeyJournalTagJob_FinishedDate" ON "CaseKeyJournalTagJob" USING btree ("FinishedDate");
CREATE UNIQUE INDEX "IX_CaseKeyJournalTagJob_Guid" ON "CaseKeyJournalTagJob" USING btree ("Guid");
CREATE INDEX "IX_CaseKeyJournalTagJob_State" ON "CaseKeyJournalTagJob" USING btree ("StateId", "Id");
CREATE INDEX "IX_CaseKeyJournalTagJob_UndoOfGuid" ON "CaseKeyJournalTagJob" USING btree ("UndoOfGuid") WHERE "UndoOfGuid" IS NOT NULL;
CREATE INDEX "IX_CaseKeyJournalTagJob_User_Workflow" ON "CaseKeyJournalTagJob" USING btree ("RequestedUser", "CaseWorkflowGuid", "Id" DESC);
```

## CaseKeyJournalTagJob relationships

These tables join to the CaseKeyJournalTagJob table:

```text
"CaseKeyJournalTagJobRow"."CaseKeyJournalTagJobId" = "CaseKeyJournalTagJob"."Id" (declared, many to one, "CaseKeyJournalTagJobRow" not readable by dynamic SQL, "CaseKeyJournalTagJob" not readable by dynamic SQL)
```

The diagram of the CaseKeyJournalTagJob table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseKeyJournalTagJob["CaseKeyJournalTagJob (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    CaseKeyJournalTagJobRow["CaseKeyJournalTagJobRow (not readable by dynamic SQL)"] {
        bigint CaseKeyJournalTagJobId FK
    }
    CaseKeyJournalTagJobRow }o--|| CaseKeyJournalTagJob : "CaseKeyJournalTagJobId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseKeyJournalTagJob", "CaseKeyJournalTagJobRow". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseKeyJournalTagJob code

The CaseKeyJournalTagJob table is mapped by the class `Jube.Data.Poco.CaseKeyJournalTagJob` in `Jube.Data/Poco/CaseKeyJournalTagJob.cs`.
