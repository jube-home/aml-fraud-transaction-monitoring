---
layout: default
title: CaseStatusTransition
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseStatusTransition

One row for each stay of a case in a Case Workflow Status: when it entered the status, why, who moved it, and when and why it left, with the time spent. The row still open (no exit) is the status the case is in now; at most one row per case is open. It is what makes service levels measurable, as the time taken to move between statuses cannot be recovered from the case itself, and it feeds the cumulative flow, bottleneck and status dwell analysis. Written when a case is created, changes status, is escalated, is closed or is reopened.

The CaseStatusTransition table is in the Cases area of the database schema and has 12 columns.

Dynamic SQL may not read the CaseStatusTransition table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseStatusTransition columns

```sql
CREATE TABLE "CaseStatusTransition" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    -- Server-assigned identity of the stay.
    "CaseId" integer NOT NULL,
    -- The case; the stays are removed with the case.
    "CaseWorkflowGuid" uuid NOT NULL,
    -- The Case Workflow of the case, repeated here so stays can be analysed per workflow without joining the case.
    "CaseWorkflowStatusGuid" uuid NOT NULL,
    -- The Case Workflow Status the case entered and stayed in.
    "PreviousCaseWorkflowStatusGuid" uuid,
    -- The status the case came from; null when the case was created in this status.
    "EnterReasonId" smallint NOT NULL,
    -- Why the case entered the status. 1 Created, 2 Status changed (by a person or an agent), 3 Reopened (a closed case was reopened into this status), 4 Escalated (the engine moved it to a higher priority status when another activation fired).
    "EnteredDate" timestamp without time zone NOT NULL,
    -- When the case entered the status (UTC).
    "EnteredUser" text,
    -- The user who moved the case into the status; null when the engine did.
    "ExitReasonId" smallint,
    -- Why the case left the status. 1 Moved to another status, 2 Closed. Null while the case is still in the status.
    "ExitedDate" timestamp without time zone,
    -- When the case left the status (UTC); null while it is still there.
    "ExitedUser" text,
    -- The user who moved or closed the case out of the status; null when the engine did or the case is still there.
    "DurationSeconds" integer,
    -- Seconds spent in the status, set when the case leaves it; null while the case is still there.
    CONSTRAINT "PK_CaseStatusTransition" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseStatusTransition_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id") ON DELETE CASCADE
);
COMMENT ON TABLE "CaseStatusTransition" IS 'One row for each stay of a case in a Case Workflow Status: when it entered the status, why, who moved it, and when and why it left, with the time spent. The row still open (no exit) is the status the case is in now; at most one row per case is open. It is what makes service levels measurable, as the time taken to move between statuses cannot be recovered from the case itself, and it feeds the cumulative flow, bottleneck and status dwell analysis. Written when a case is created, changes status, is escalated, is closed or is reopened.';
```

## CaseStatusTransition indexes

```sql
CREATE INDEX "IX_CaseStatusTransition_CaseId_EnteredDate" ON "CaseStatusTransition" USING btree ("CaseId", "EnteredDate");
CREATE UNIQUE INDEX "IX_CaseStatusTransition_CaseId_Open" ON "CaseStatusTransition" USING btree ("CaseId") WHERE "ExitedDate" IS NULL;
CREATE INDEX "IX_CaseStatusTransition_ExitedDate" ON "CaseStatusTransition" USING btree ("ExitedDate") WHERE "ExitedDate" IS NOT NULL;
CREATE INDEX "IX_CaseStatusTransition_Workflow_Status_Entered" ON "CaseStatusTransition" USING btree ("CaseWorkflowGuid", "CaseWorkflowStatusGuid", "EnteredDate");
```

## CaseStatusTransition relationships

The CaseStatusTransition table joins to these tables:

```text
"CaseStatusTransition"."CaseId" = "Case"."Id" (declared, many to one, "CaseStatusTransition" not readable by dynamic SQL)
```

The diagram of the CaseStatusTransition table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseStatusTransition["CaseStatusTransition (not readable by dynamic SQL)"] {
        bigint Id PK
        int CaseId FK
    }
    CaseStatusTransition }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseStatusTransition". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseStatusTransition code

The CaseStatusTransition table is mapped by the class `Jube.Data.Poco.CaseStatusTransition` in `Jube.Data/Poco/CaseStatusTransition.cs`.
