---
layout: default
title: CaseView
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseView

The last time each user looked at each Case, and what they saw: the newest case event and the risk assessment in force. It is what lets the Cases page say what has changed on a case since the user last looked, which is how a case that has come back to someone reads as new work and not noise. One row per user and case; peeking or opening a case refreshes it.

The CaseView table is in the Cases area of the database schema and has 6 columns.

Dynamic SQL may not read the CaseView table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseView columns

```sql
CREATE TABLE "CaseView" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the view record.
    "CaseId" integer NOT NULL,
    -- The Case that was viewed; the record is removed with the case.
    "User" text NOT NULL,
    -- The user who viewed the case.
    "LastViewedDate" timestamp without time zone NOT NULL,
    -- When the user last looked at the case (UTC).
    "LastViewedCaseEventId" integer,
    -- Identity of the newest case event that existed when the user last looked; events with a higher identity are what is new to them. Null when the case had no events.
    "LastViewedRiskSequence" integer,
    -- Sequence of the risk assessment in force when the user last looked; a higher current sequence means the risk has been recomputed since. Null when the case had no assessment.
    CONSTRAINT "PK_CaseView" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseView_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseView" IS 'The last time each user looked at each Case, and what they saw: the newest case event and the risk assessment in force. It is what lets the Cases page say what has changed on a case since the user last looked, which is how a case that has come back to someone reads as new work and not noise. One row per user and case; peeking or opening a case refreshes it.';
```

## CaseView indexes

```sql
CREATE UNIQUE INDEX "IX_CaseView_CaseId_User" ON "CaseView" USING btree ("CaseId", "User");
CREATE INDEX "IX_CaseView_User" ON "CaseView" USING btree ("User");
```

## CaseView relationships

The CaseView table joins to these tables:

```text
"CaseView"."CaseId" = "Case"."Id" (declared, many to one, "CaseView" not readable by dynamic SQL)
```

The diagram of the CaseView table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseView["CaseView (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId FK
    }
    CaseView }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseView". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseView code

The CaseView table is mapped by the class `Jube.Data.Poco.CaseView` in `Jube.Data/Poco/CaseView.cs`.
