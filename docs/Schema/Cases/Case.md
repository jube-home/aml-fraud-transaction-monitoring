---
layout: default
title: Case
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# Case

A case raised against one archived invocation and worked by a human, identified by CaseKey and CaseKeyValue -- the search key name and the value it was raised against, and the pair every case lookup tool (CaseByCaseKeyValueGet, CaseNoteListByCaseKeyValue, CaseEventByCaseKeyValueGet, CaseFileListByCaseKeyValue and the rest) is addressed by. This identity lives here, not on CaseWorkflow. Beyond the identity: who has it locked, where it sits in the open and closed cycle, its rating, its diary date, and the workflow and status it belongs to. The payload is denormalised into Json so a case can be read without the archive.

The Case table is in the Cases area of the database schema and has 41 columns.

Dynamic SQL may read the Case table.

## Case columns

Case: columns 1 to 21 of 41.

```sql
CREATE TABLE "Case" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "DiaryDate" timestamp without time zone,
    "CreatedDate" timestamp without time zone,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "LockedUser" text,
    "LockedDate" timestamp without time zone,
    "ClosedStatusId" smallint,
    -- Where the case stands in the open and closed cycle. 0=Open, 1=Suspend Open, 2=Suspend Closed, 3=Closed, 4=Suspend Bypass. Only 3 is closed, and it is the only value that sets ClosedDate and ClosedUser; a case at 0, 1, 2 or 4 is still outstanding and counts towards the existing case checks. A case may only be moved to 3 from 0, 1 or 2.
    "ClosedDate" timestamp without time zone,
    "ClosedUser" text,
    "CaseKey" text,
    "Diary" smallint,
    "DiaryUser" text,
    "Json" jsonb,
    "Rating" smallint,
    "CaseKeyValue" text,
    "LastClosedStatus" smallint,
    "ClosedStatusMigrationDate" timestamp without time zone,
    "CaseWorkflowGuid" uuid,
    "CaseWorkflowStatusGuid" uuid,
    "EntityAnalysisModelActivationRuleGuid" uuid
    -- The activation rule whose firing created the case, so that the precision of that rule against closed cases can be measured when the case risk is assessed. Null for cases created before this column existed and for cases not created by an activation rule.
);
COMMENT ON TABLE "Case" IS 'A case raised against one archived invocation and worked by a human, identified by CaseKey and CaseKeyValue -- the search key name and the value it was raised against, and the pair every case lookup tool (CaseByCaseKeyValueGet, CaseNoteListByCaseKeyValue, CaseEventByCaseKeyValueGet, CaseFileListByCaseKeyValue and the rest) is addressed by. This identity lives here, not on CaseWorkflow. Beyond the identity: who has it locked, where it sits in the open and closed cycle, its rating, its diary date, and the workflow and status it belongs to. The payload is denormalised into Json so a case can be read without the archive.';
```

Case: columns 22 to 41 of 41.

```sql
ALTER TABLE "Case" ADD COLUMN "RiskCheckedDate" timestamp without time zone;
-- When the case risk worker last evaluated this case (UTC), whether or not that evaluation changed anything and so wrote a new assessment. Null means the case has not been evaluated since it was created or changed, which is what makes the worker pick it up first. Closed cases are never evaluated again.
ALTER TABLE "Case" ADD COLUMN "DiaryTypeId" smallint DEFAULT (1) NOT NULL;
-- What the diary on an open case is for, read only while Diary is 1. 1 Review, an ordinary reminder; 2 Customer response, a deadline for the customer to answer; 3 Regulatory deadline, a mandatory clock that puts the case in the Mandatory lane; 4 Payment hold, a held payment that decides at the diary date and puts the case in the Live money lane.
ALTER TABLE "Case" ADD COLUMN "RiskRecheckTriggerId" smallint;
-- Why the case ranking must be recomputed ahead of the next sweep, using the same codes as CaseRiskAssessment.TriggerId: 5 Diary or lane threshold, 9 Risk model changed. Set by whatever asks for the recompute and cleared by the case risk worker when it has assessed the case. Null means no recompute is waiting.
ALTER TABLE "Case" ADD COLUMN "QaSampleStatusId" smallint DEFAULT (0) NOT NULL;
-- Whether the case was picked at random for a quality review. 0 not yet decided, 1 decided against, 2 picked. The decision is made once, the first time the case is assessed while it is low priority, so the sampled share stays at the configured rate. A picked case is ordered ahead of ordinary cases until it closes.
ALTER TABLE "Case" ADD COLUMN "QaSampleDate" timestamp without time zone;
-- When the case was picked for a quality review. Null when it was not.
ALTER TABLE "Case" ADD COLUMN "ChecklistReconciledDate" timestamp without time zone;
-- The UTC time at which the last reconcile of the checklist of the case began, not ended, so that an event arriving while it ran leaves the case stale. Null means the checklist has never been reconciled and is reconciled on the next read.
ALTER TABLE "Case" ADD COLUMN "ChecklistStaleDate" timestamp without time zone;
-- Set to the current UTC time whenever something happens to the case that could change which checklist items are shown: any case timeline event other than the checklist's own, and a new activation attached to an existing case. The case is stale, and its checklist is reconciled the next time it is read, when this is later than ChecklistReconciledDate. Only a timestamp is written on the hot path; no show condition runs.
ALTER TABLE "Case" ADD COLUMN "RiskLaneId" smallint;
-- The lane of the latest risk assessment of the case, copied from CaseRiskAssessment when an assessment is written so that the Cases page can order and filter by it from an index. CaseRiskAssessment remains the history.
ALTER TABLE "Case" ADD COLUMN "RiskPriority" integer;
-- The Priority of the latest risk assessment, copied as RiskLaneId is.
ALTER TABLE "Case" ADD COLUMN "RiskLikelihoodProbability" double precision;
-- The likelihood probability of the latest risk assessment, copied as RiskLaneId is.
ALTER TABLE "Case" ADD COLUMN "RiskNextDeadlineDate" timestamp without time zone;
-- The next deadline of the latest risk assessment (UTC), copied as RiskLaneId is.
ALTER TABLE "Case" ADD COLUMN "RiskValue" double precision;
-- The money value the latest risk assessment weighed, from its impact components, copied as RiskLaneId is.
ALTER TABLE "Case" ADD COLUMN "RiskSequence" integer;
-- The Sequence of the CaseRiskAssessment row the Risk columns were copied from; null until the case has been assessed.
ALTER TABLE "Case" ADD COLUMN "ClosedReasonId" smallint;
-- Enumeration (CaseCloseReason) of why the case was closed, chosen by the analyst at close: 1 False positive known customer activity, 2 False positive rule too broad, 3 Duplicate of another case, 4 Insufficient evidence, 5 Suspicion confirmed and reported, 6 Fraud confirmed loss prevented, 7 Customer contacted and explained, 8 Other. Null when the case is open or was closed without a reason. Cleared when the case is reopened.
ALTER TABLE "Case" ADD COLUMN "ClosedReasonNote" character varying(1000);
-- Optional free text the analyst entered with the close reason. Null when the case is open. Cleared when the case is reopened.
ALTER TABLE "Case" ADD COLUMN "LegalHold" smallint;
-- Flag (1 true, 0 false). While 1 the retention purge never removes the archived transaction the case was raised from, whatever its age.
ALTER TABLE "Case" ADD COLUMN "LegalHoldReason" character varying(500);
-- Why the case is under legal hold, required when the hold is set.
ALTER TABLE "Case" ADD COLUMN "LegalHoldUser" text;
-- Who last set or cleared the legal hold.
ALTER TABLE "Case" ADD COLUMN "LegalHoldDate" timestamp without time zone;
-- When the legal hold was last set or cleared (UTC).
ALTER TABLE "Case" ADD COLUMN "SimilarityCheckedDate" timestamp without time zone;
-- When the similarity sweep last rebuilt the similarity vector of the case, in UTC. Null means it has never been built. An open case is rebuilt again once this is old; a closed case is rebuilt once after it closes and then left alone.
```

Case: constraints.

```sql
ALTER TABLE "Case" ADD CONSTRAINT "PK_Case" PRIMARY KEY ("Id");
```

## Case indexes

```sql
CREATE INDEX "Case_CaseKey_CaseKeyValue_CaseWorkflowGuid_idx" ON "Case" USING btree ("CaseKey", "CaseKeyValue", "CaseWorkflowGuid") WHERE "ClosedStatusId" IN (0, 1, 2, 4);
CREATE INDEX "IX_Case_CaseKeyValue_Trgm" ON "Case" USING gin ("CaseKeyValue" gin_trgm_ops);
CREATE INDEX "IX_Case_CaseWorkflowGuid" ON "Case" USING btree ("CaseWorkflowGuid");
CREATE INDEX "IX_Case_CaseWorkflowGuid_ActivationRuleGuid" ON "Case" USING btree ("CaseWorkflowGuid", "EntityAnalysisModelActivationRuleGuid");
CREATE INDEX "IX_Case_CaseWorkflowStatusGuid" ON "Case" USING btree ("CaseWorkflowStatusGuid");
CREATE INDEX "IX_Case_ClosedDate_Closed" ON "Case" USING btree ("ClosedDate") WHERE "ClosedStatusId" = 3;
CREATE INDEX "IX_Case_EntityAnalysisModelInstanceEntryGuid" ON "Case" USING btree ("EntityAnalysisModelInstanceEntryGuid");
CREATE INDEX "IX_Case_Json" ON "Case" USING gin ("Json");
CREATE INDEX "IX_Case_Key_Value_Workflow_Closed" ON "Case" USING btree ("CaseKey", "CaseKeyValue", "CaseWorkflowGuid", "ClosedStatusId");
CREATE INDEX "IX_Case_LegalHold" ON "Case" USING btree ("Id") WHERE "LegalHold" = 1;
CREATE INDEX "IX_Case_RiskCheckedDate_Open" ON "Case" USING btree ("RiskCheckedDate" NULLS FIRST) WHERE "ClosedStatusId" IN (0, 1);
CREATE INDEX "IX_Case_SimilarityDue" ON "Case" USING btree ("SimilarityCheckedDate" NULLS FIRST, "Id") WHERE "SimilarityCheckedDate" IS NULL OR COALESCE("ClosedStatusId", 0) IN (0, 1) OR "ClosedDate" > "SimilarityCheckedDate";
CREATE INDEX "IX_Case_Workflow_ClosedDate" ON "Case" USING btree ("CaseWorkflowGuid", "ClosedDate") WHERE "ClosedDate" IS NOT NULL;
CREATE INDEX "IX_Case_Workflow_Created" ON "Case" USING btree ("CaseWorkflowGuid", "CreatedDate");
CREATE INDEX "IX_Case_Workflow_Deadline" ON "Case" USING btree ("CaseWorkflowGuid", "RiskNextDeadlineDate") WHERE "ClosedStatusId" IN (0, 1);
CREATE INDEX "IX_Case_Workflow_Diary_Open" ON "Case" USING btree ("CaseWorkflowGuid", "DiaryDate") WHERE "ClosedStatusId" IN (0, 1) AND "Diary" = 1;
CREATE INDEX "IX_Case_Workflow_LockedUser_Open" ON "Case" USING btree ("CaseWorkflowGuid", "LockedUser") WHERE "ClosedStatusId" IN (0, 1) AND "Locked" = 1;
CREATE INDEX "IX_Case_Workflow_Open" ON "Case" USING btree ("CaseWorkflowGuid", "CreatedDate") WHERE "ClosedStatusId" IN (0, 1);
CREATE INDEX "IX_Case_Workflow_Triage" ON "Case" USING btree ("CaseWorkflowGuid", "RiskLaneId", "RiskPriority" DESC NULLS LAST, "CreatedDate", "Id") WHERE "ClosedStatusId" IN (0, 1);
```

## Case relationships

These tables join to the Case table:

```text
"CaseAgentReplayResult"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentReplayResult" not readable by dynamic SQL)
"CaseAgentRun"."CaseId" = "Case"."Id" (by name, many to one, "CaseAgentRun" not readable by dynamic SQL)
"CaseAnalystAssessment"."CaseId" = "Case"."Id" (by name, many to one, "CaseAnalystAssessment" not readable by dynamic SQL)
"CaseChecklistEvent"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistEvent" not readable by dynamic SQL)
"CaseChecklistItem"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistItem" not readable by dynamic SQL)
"CaseChecklistOverride"."CaseId" = "Case"."Id" (by name, many to one, "CaseChecklistOverride" not readable by dynamic SQL)
"CaseDecisionRequest"."CaseId" = "Case"."Id" (mapped in code, many to one, "CaseDecisionRequest" not readable by dynamic SQL)
"CaseEvent"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseFile"."CaseId" = "Case"."Id" (declared, many to one)
"CaseKeyJournalPin"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalPin" not readable by dynamic SQL)
"CaseKeyJournalReplay"."CaseId" = "Case"."Id" (declared, many to one, "CaseKeyJournalReplay" not readable by dynamic SQL)
"CaseNote"."CaseId" = "Case"."Id" (declared, many to zero or one)
"CaseQaReview"."CaseId" = "Case"."Id" (by name, many to one, "CaseQaReview" not readable by dynamic SQL)
"CaseReport"."CaseId" = "Case"."Id" (declared, many to one, "CaseReport" not readable by dynamic SQL)
"CaseResearch"."CaseId" = "Case"."Id" (declared, many to one)
"CaseRiskAssessment"."CaseId" = "Case"."Id" (declared, many to one, "CaseRiskAssessment" not readable by dynamic SQL)
"CaseServiceLevelBreach"."CaseId" = "Case"."Id" (by name, many to one, "CaseServiceLevelBreach" not readable by dynamic SQL)
"CaseSimilarityComponent"."CaseId" = "Case"."Id" (by name, many to one, "CaseSimilarityComponent" not readable by dynamic SQL)
"CaseStatusTransition"."CaseId" = "Case"."Id" (declared, many to one, "CaseStatusTransition" not readable by dynamic SQL)
"CaseSuppression"."CaseId" = "Case"."Id" (declared, many to one)
"CaseSuppressionVersion"."CaseId" = "Case"."Id" (by name, many to one)
"CaseTag"."CaseId" = "Case"."Id" (by name, many to one, "CaseTag" not readable by dynamic SQL)
"CaseView"."CaseId" = "Case"."Id" (declared, many to one, "CaseView" not readable by dynamic SQL)
"CaseWorkflowDispatch"."CaseId" = "Case"."Id" (by name, many to zero or one, "CaseWorkflowDispatch" not readable by dynamic SQL)
"CaseWorkflowFormEntry"."CaseId" = "Case"."Id" (declared, many to zero or one)
"GraphPattern"."CaseId" = "Case"."Id" (by name, many to zero or one)
"ProcessDecisionLog"."CaseId" = "Case"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL)
"UserNotification"."CaseId" = "Case"."Id" (by name, many to zero or one, "UserNotification" not readable by dynamic SQL)
```

The Case table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflow"."Guid" = "Case"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowStatus"."Guid" = "Case"."CaseWorkflowStatusGuid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the Case table shows it with 8 of the 30 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseEvent {
        int CaseId FK
    }
    CaseFile {
        int CaseId FK
    }
    CaseKeyJournalPin["CaseKeyJournalPin (not readable by dynamic SQL)"] {
        int CaseId FK
    }
    CaseKeyJournalReplay["CaseKeyJournalReplay (not readable by dynamic SQL)"] {
        int CaseId FK
    }
    CaseNote {
        int CaseId FK
    }
    CaseReport["CaseReport (not readable by dynamic SQL)"] {
        int CaseId FK
    }
    CaseResearch {
        int CaseId FK
    }
    CaseRiskAssessment["CaseRiskAssessment (not readable by dynamic SQL)"] {
        int CaseId FK
    }
    CaseEvent }o--o| Case : "CaseId = Id, declared"
    CaseFile }o--|| Case : "CaseId = Id, declared"
    CaseKeyJournalPin }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
    CaseKeyJournalReplay }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
    CaseNote }o--o| Case : "CaseId = Id, declared"
    CaseReport }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
    CaseResearch }o--|| Case : "CaseId = Id, declared"
    CaseRiskAssessment }o--|| Case : "CaseId = Id, declared, not readable by dynamic SQL"
```

The diagram does not draw the other 22 related tables of the Case table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseKeyJournalPin", "CaseKeyJournalReplay", "CaseReport", "CaseRiskAssessment". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## Case code

The Case table is mapped by the class `Jube.Data.Poco.Case` in `Jube.Data/Poco/Case.cs`.
