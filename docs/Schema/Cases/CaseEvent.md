---
layout: default
title: CaseEvent
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseEvent

The audit trail of a case: one row per thing that happened to it, with the before and after values where the event records a change. CaseEventTypeId says what happened.

The CaseEvent table is in the Cases area of the database schema and has 9 columns.

Dynamic SQL may read the CaseEvent table.

## CaseEvent columns

```sql
CREATE TABLE "CaseEvent" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseEventTypeId" integer,
    -- What happened to the case. 1=Automatic Unlock, 2=Skim Case, 3=Automatic Lock, 4=Full Case Fetch, 5=Closed, 6=Manual Lock, 7=Diary (set, or its type changed; After holds the diary type), 8=Workflow Change, 9=Status Change, 10=Diary Date Change, 11=Rating Change, 12=Suspend Closed, 13=Suspend Open, 14=Allocate Lock, 15=Process Expired Case, 16=Peek (the case summary was read without taking the lock), 17=Automatic Escalation (the escalation rule of the status moved the case on), 18=Lock Broken (a supervisor released the lock; Before holds the user who held it and After the reason when one was given), 19=Diary Cleared (Before holds the diary type that was cleared), 20=QA Sampled (the case was picked at random for a quality review; After holds the sample rate), 21=Checklist Item Shown, 22=Checklist Item Hidden, 23=Checklist Item Checked, 24=Checklist Item Unchecked, 25=Checklist Gate Blocked, 26=Checklist Gate Overridden, 27=Checklist Gate Bypassed, 28=Checklist Item SLA Breached (for 21 to 28 Before holds the item name and After the Id of the CaseChecklistEvent row with the detail)., 29=Triage Recommended (the triage agent recommended an outcome; After holds the CaseStatusOutcome id, 0 being inconclusive), 30=Triage Accepted (an analyst accepted the recommendation; Before holds the outcome id), 31=Triage Overridden (an analyst overrode it; Before holds the outcome id and After the reason)., 32=Legal Hold Placed (a supervisor placed the case under legal hold; After holds the reason), 33=Legal Hold Lifted (a supervisor lifted it)., 34=Analyst Assessment Recorded (an analyst recorded their own view of the likelihood; Before holds the CaseAnalystLikelihood id of the view that stood, After the new one), 35=Analyst Assessment Withdrawn (its author withdrew it; Before holds its CaseAnalystLikelihood id)., 36=Case Linked (the case was linked to another case; After holds the other case and the reason), 37=Case Unlinked (the link to another case was removed; Before holds the other case). Anything else renders as Unknown. Before and After carry the old and new values for the change the event records. The time to first view of a case is measured from creation to the first event of type 2, 4 or 16, and the time to ownership to the first event of type 2, 3, 6 or 14.
    "Before" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "CaseKey" text,
    "After" text,
    "CaseKeyValue" text,
    "CaseId" integer,
    CONSTRAINT "PK_CaseEvent" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseEvent_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id")
);
COMMENT ON TABLE "CaseEvent" IS 'The audit trail of a case: one row per thing that happened to it, with the before and after values where the event records a change. CaseEventTypeId says what happened.';
```

## CaseEvent indexes

```sql
CREATE INDEX "IX_CaseEvent_CaseId_Id" ON "CaseEvent" USING btree ("CaseId", "Id");
CREATE INDEX "IX_CaseEvent_CaseKey_CaseKeyValue" ON "CaseEvent" USING btree ("CaseKey", "CaseKeyValue");
CREATE INDEX "IX_CaseEvent_CreatedDate" ON "CaseEvent" USING btree ("CreatedDate");
CREATE INDEX "IX_CaseEvent_Type_CreatedDate" ON "CaseEvent" USING btree ("CaseEventTypeId", "CreatedDate") INCLUDE ("CaseId", "CreatedUser");
```

## CaseEvent relationships

The CaseEvent table joins to these tables:

```text
"CaseEvent"."CaseId" = "Case"."Id" (declared, many to zero or one)
```

These tables join to the CaseEvent table:

```text
"CaseChecklistEvent"."CaseEventId" = "CaseEvent"."Id" (by name, many to zero or one, "CaseChecklistEvent" not readable by dynamic SQL)
```

The diagram of the CaseEvent table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseChecklistEvent["CaseChecklistEvent (not readable by dynamic SQL)"] {
        int CaseEventId
    }
    CaseEvent {
        int Id PK
        int CaseId FK
    }
    CaseChecklistEvent }o..o| CaseEvent : "CaseEventId = Id, by name, not readable by dynamic SQL"
    CaseEvent }o--o| Case : "CaseId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseChecklistEvent". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseEvent code

The CaseEvent table is mapped by the class `Jube.Data.Poco.CaseEvent` in `Jube.Data/Poco/CaseEvent.cs`.
