---
layout: default
title: CaseKeyJournalPeer
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseKeyJournalPeer

How the case keys of a Case Workflow compare with one another on each numeric field of the Case Key Journal, so that a key can be read against its peers as well as against its own history. One row per workflow, case key, field and segment, holding the distribution of the median of the field for each case key in the window. It is rebuilt by the jobs server from the Archive; until it has been, the journal says peers are not available. Each rebuild updates the row for a workflow, case key, field and segment in place, or adds it, and marks as deleted any row it did not rebuild, so that a distribution that no longer qualifies stops being used without being removed. Rows are never edited by hand.

The CaseKeyJournalPeer table is in the Cases area of the database schema and has 19 columns.

Dynamic SQL may not read the CaseKeyJournalPeer table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseKeyJournalPeer columns

```sql
CREATE TABLE "CaseKeyJournalPeer" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the peer distribution.
    "CaseWorkflowGuid" uuid NOT NULL,
    -- The Case Workflow whose model scored the transactions, matching Guid on CaseWorkflow.
    "CaseKey" text NOT NULL,
    -- The payload field whose values are the case keys being compared, such as AccountId. A workflow can have several, and each is compared only with the others of its own kind.
    "Field" text NOT NULL,
    -- The journal column the distribution is of, named as the Case Key Journal names it, such as Amount or abstraction:Volume.
    "Segment" text,
    -- The value of the workflow's segment field (a Case Workflow XPath with Segment set) that the peers share, such as a customer tier. Null for all keys of the workflow.
    "KeyCount" integer NOT NULL,
    -- How many case keys the distribution is of. A distribution is only stored for at least 20 keys.
    "RowCount" integer NOT NULL,
    -- How many transactions those keys had in the window.
    "Median" double precision NOT NULL,
    -- Median, across the keys, of each key's median value of the field.
    "Scale" double precision NOT NULL,
    -- Robust spread of the key medians: the scaled median absolute deviation, falling back to the interquartile range and then the standard deviation. A key is scored against it as a robust z-score.
    "Q1" double precision NOT NULL,
    -- First quartile of the key medians.
    "Q3" double precision NOT NULL,
    -- Third quartile of the key medians.
    "Minimum" double precision NOT NULL,
    -- Smallest key median.
    "Maximum" double precision NOT NULL,
    -- Largest key median.
    "Mean" double precision NOT NULL,
    -- Mean of the key medians.
    "Bins" jsonb NOT NULL,
    -- Histogram of the key medians as a JSON array of objects with From, To and Count, used to place a key as a percentile of its peers.
    "WindowDays" integer NOT NULL,
    -- How many days of transactions the distribution was built from.
    "ComputedDate" timestamp without time zone NOT NULL,
    -- When the distribution was built (UTC).
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 1 when the last rebuild did not produce this distribution, for example because fewer than 20 keys now have the field; the journal ignores it. A later rebuild that produces it again sets this back to 0.
    "DeletedDate" timestamp without time zone,
    -- When the distribution was marked deleted (UTC), null while it is in use.
    CONSTRAINT "PK_CaseKeyJournalPeer" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseKeyJournalPeer" IS 'How the case keys of a Case Workflow compare with one another on each numeric field of the Case Key Journal, so that a key can be read against its peers as well as against its own history. One row per workflow, case key, field and segment, holding the distribution of the median of the field for each case key in the window. It is rebuilt by the jobs server from the Archive; until it has been, the journal says peers are not available. Each rebuild updates the row for a workflow, case key, field and segment in place, or adds it, and marks as deleted any row it did not rebuild, so that a distribution that no longer qualifies stops being used without being removed. Rows are never edited by hand.';
```

## CaseKeyJournalPeer indexes

```sql
CREATE UNIQUE INDEX "IX_CaseKeyJournalPeer_Workflow_Field_Segment" ON "CaseKeyJournalPeer" USING btree ("CaseWorkflowGuid", "CaseKey", "Field", (COALESCE("Segment", '')));
```

## CaseKeyJournalPeer relationships

The CaseKeyJournalPeer table has no declared, mapped or by name relationships.

## CaseKeyJournalPeer code

The CaseKeyJournalPeer table is mapped by the class `Jube.Data.Poco.CaseKeyJournalPeer` in `Jube.Data/Poco/CaseKeyJournalPeer.cs`.
