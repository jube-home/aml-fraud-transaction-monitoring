---
layout: default
title: CaseWorkflowStatusVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowStatusVersion

Audit history for CaseWorkflowStatus. On update the superseded CaseWorkflowStatus row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowStatusId points back at the live row. See CaseWorkflowStatus for what the columns mean.

The CaseWorkflowStatusVersion table is in the Case Workflows area of the database schema and has 36 columns.

Dynamic SQL may read the CaseWorkflowStatusVersion table.

## CaseWorkflowStatusVersion columns

CaseWorkflowStatusVersion: columns 1 to 18 of 36.

```sql
CREATE TABLE "CaseWorkflowStatusVersion" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowStatusId" integer,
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
    "ForeColor" text,
    "BackColor" text,
    "Version" integer,
    "EnableHttpEndpoint" smallint
);
COMMENT ON TABLE "CaseWorkflowStatusVersion" IS 'Audit history for CaseWorkflowStatus. On update the superseded CaseWorkflowStatus row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowStatusId points back at the live row. See CaseWorkflowStatus for what the columns mean.';
```

CaseWorkflowStatusVersion: columns 19 to 36 of 36.

```sql
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "HttpEndpoint" text;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "HttpEndpointTypeId" smallint;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "EnableNotification" smallint;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "NotificationTypeId" smallint;
-- Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "NotificationDestination" text;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "NotificationSubject" text;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "NotificationBody" text;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "OutcomeId" smallint DEFAULT (0) NOT NULL;
-- Version history copy of CaseWorkflowStatus.OutcomeId. 0 Not an outcome, 1 Confirmed, 2 Not confirmed.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "MaxDwellMinutes" integer;
-- Version history copy of CaseWorkflowStatus.MaxDwellMinutes.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "EscalationTriggerId" smallint;
-- Version history copy of CaseWorkflowStatus.EscalationTriggerId.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "EscalationThreshold" integer;
-- Version history copy of CaseWorkflowStatus.EscalationThreshold.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "EscalationTargetCaseWorkflowStatusGuid" uuid;
-- Version history copy of CaseWorkflowStatus.EscalationTargetCaseWorkflowStatusGuid.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "EscalationReleaseLock" smallint DEFAULT (0) NOT NULL;
-- Version history copy of CaseWorkflowStatus.EscalationReleaseLock.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "Sql" text;
-- The value of Sql at the time the version was recorded.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow Status carried at the moment this superseded version was copied out of the live row in CaseWorkflowStatus.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "MaxDwellInterval" text;
-- Version history copy of CaseWorkflowStatus.MaxDwellInterval.
ALTER TABLE "CaseWorkflowStatusVersion" ADD COLUMN "MaxDwellValue" integer;
-- Version history copy of CaseWorkflowStatus.MaxDwellValue.
```

CaseWorkflowStatusVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowStatusVersion" ADD CONSTRAINT "PK_CaseWorkflowStatusVersion" PRIMARY KEY ("Id");
```

## CaseWorkflowStatusVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowStatusVersion_CaseWorkflowStatusId" ON "CaseWorkflowStatusVersion" USING btree ("CaseWorkflowStatusId");
```

## CaseWorkflowStatusVersion relationships

The CaseWorkflowStatusVersion table joins to these tables:

```text
"CaseWorkflowStatusVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowStatusVersion"."CaseWorkflowStatusId" = "CaseWorkflowStatus"."Id" (by name, many to zero or one)
```

The diagram of the CaseWorkflowStatusVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowStatus {
        bigint Id PK
    }
    CaseWorkflowStatusVersion {
        bigint Id PK
        int CaseWorkflowStatusId
        int CaseWorkflowId
    }
    CaseWorkflowStatusVersion }o..o| CaseWorkflow : "CaseWorkflowId = Id, by name"
    CaseWorkflowStatusVersion }o..o| CaseWorkflowStatus : "CaseWorkflowStatusId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## CaseWorkflowStatusVersion code

The CaseWorkflowStatusVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowStatusVersion` in `Jube.Data/Poco/CaseWorkflowStatusVersion.cs`.
