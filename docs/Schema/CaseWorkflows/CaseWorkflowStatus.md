---
layout: default
title: CaseWorkflowStatus
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowStatus

A status a case in this workflow may hold, with the colours it is painted in and its ordering priority, optionally calling an HTTP endpoint and sending a notification when a case moves into it.

The CaseWorkflowStatus table is in the Case Workflows area of the database schema and has 37 columns.

Dynamic SQL may read the CaseWorkflowStatus table.

## CaseWorkflowStatus columns

CaseWorkflowStatus: columns 1 to 19 of 37.

```sql
CREATE TABLE "CaseWorkflowStatus" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowId" integer,
    "Priority" smallint,
    "Name" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "InheritedId" integer,
    "ForeColor" text,
    "BackColor" text,
    "Version" integer,
    "EnableHttpEndpoint" smallint,
    "HttpEndpoint" text
);
COMMENT ON TABLE "CaseWorkflowStatus" IS 'A status a case in this workflow may hold, with the colours it is painted in and its ordering priority, optionally calling an HTTP endpoint and sending a notification when a case moves into it.';
```

CaseWorkflowStatus: columns 20 to 37 of 37.

```sql
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "HttpEndpointTypeId" smallint;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "ImportId" integer;
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "OutcomeId" smallint DEFAULT (0) NOT NULL;
-- What closing a case in this status says about the alert. 0 Not an outcome (the case is still in progress or the status says nothing about the alert), 1 Confirmed (the alert was real, a true positive), 2 Not confirmed (a false positive). Closed cases in a Confirmed or Not confirmed status are the outcomes the case risk likelihood is calibrated against; suspend-bypass closures are never counted.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "MaxDwellMinutes" integer;
-- Calculated by the application from MaxDwellInterval and MaxDwellValue on every write; kept for queries. Service level: the most minutes a case may stay in this status before it counts as overdue there. Null means no target.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "EscalationTriggerId" smallint;
-- Escalation automation: what makes an open case in this status move on by itself. 1 Time in status reaches EscalationThreshold minutes, 2 Case is older than the workflow resolution target, 3 Case lane is at or more urgent than lane EscalationThreshold (1 Live money, 2 Mandatory, 3 Deadline near), 4 Case Priority is at or above EscalationThreshold, 5 The case diary deadline has passed. Null means no automatic escalation.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "EscalationThreshold" integer;
-- Escalation automation: the minutes, lane or Priority that EscalationTriggerId compares against. Unused by triggers 2 and 5.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "EscalationTargetCaseWorkflowStatusGuid" uuid;
-- Escalation automation: the status of the same workflow the case moves to. Its priority must be stronger than this status (a lower Priority number), so that automatic escalation can never loop.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "EscalationReleaseLock" smallint DEFAULT (0) NOT NULL;
-- Escalation automation: 1 releases the lock held on the case when it moves, so that another analyst may take it. 0 leaves the lock as it is.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "Sql" text;
-- Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow Status is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "MaxDwellInterval" text;
-- Unit of the longest stay in the status: n minutes, h hours, d days. Read with MaxDwellValue.
ALTER TABLE "CaseWorkflowStatus" ADD COLUMN "MaxDwellValue" integer;
-- How many MaxDwellInterval units the longest stay in the status lasts. Null means no target.
```

CaseWorkflowStatus: constraints.

```sql
ALTER TABLE "CaseWorkflowStatus" ADD CONSTRAINT "PK_CaseWorkflowStatus" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowStatus" ADD CONSTRAINT "FK_CaseWorkflowStatus_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowStatus" ADD CONSTRAINT "FK_CaseWorkflowStatus_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
```

## CaseWorkflowStatus indexes

```sql
CREATE INDEX "IX_CaseWorkflowStatus_CaseWorkflowId_Deleted" ON "CaseWorkflowStatus" USING btree ("CaseWorkflowId", "Deleted");
CREATE INDEX "IX_CaseWorkflowStatus_Guid" ON "CaseWorkflowStatus" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflowStatus_ImportId" ON "CaseWorkflowStatus" USING btree ("ImportId");
```

## CaseWorkflowStatus relationships

The CaseWorkflowStatus table joins to these tables:

```text
"CaseWorkflowStatus"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowStatus"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the CaseWorkflowStatus table:

```text
"CaseWorkflowStatusVersion"."CaseWorkflowStatusId" = "CaseWorkflowStatus"."Id" (by name, many to zero or one)
```

The CaseWorkflowStatus table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflowChecklist"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown, "CaseWorkflowChecklist" not readable by dynamic SQL)
"CaseWorkflowStatus"."Guid" = "Case"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatus"."Guid" = "EntityAnalysisModelActivationRule"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatusRole"."CaseWorkflowStatusGuid" = "CaseWorkflowStatus"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflowStatus table shows it with 7 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        uuid CaseWorkflowStatusGuid
    }
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowChecklist["CaseWorkflowChecklist (not readable by dynamic SQL)"] {
        uuid CaseWorkflowStatusGuid
    }
    CaseWorkflowStatus {
        bigint Id PK
        int CaseWorkflowId FK
        uuid Guid
        int ImportId FK
    }
    CaseWorkflowStatusRole {
        uuid CaseWorkflowStatusGuid
    }
    CaseWorkflowStatusVersion {
        int CaseWorkflowStatusId
    }
    EntityAnalysisModelActivationRule {
        uuid CaseWorkflowStatusGuid
    }
    Import {
        int Id PK
    }
    CaseWorkflowChecklist }o..o{ CaseWorkflowStatus : "CaseWorkflowStatusGuid = Guid, mapped in code, direction unknown, not readable by dynamic SQL"
    CaseWorkflowStatus }o..o{ Case : "Guid = CaseWorkflowStatusGuid, mapped in code, direction unknown"
    CaseWorkflowStatus }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowStatus }o..o{ EntityAnalysisModelActivationRule : "Guid = CaseWorkflowStatusGuid, mapped in code, direction unknown"
    CaseWorkflowStatus }o--o| Import : "ImportId = Id, declared"
    CaseWorkflowStatusRole }o..o{ CaseWorkflowStatus : "CaseWorkflowStatusGuid = Guid, mapped in code, direction unknown"
    CaseWorkflowStatusVersion }o..o| CaseWorkflowStatus : "CaseWorkflowStatusId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseWorkflowChecklist". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowStatus code

The CaseWorkflowStatus table is mapped by the class `Jube.Data.Poco.CaseWorkflowStatus` in `Jube.Data/Poco/CaseWorkflowStatus.cs`.
