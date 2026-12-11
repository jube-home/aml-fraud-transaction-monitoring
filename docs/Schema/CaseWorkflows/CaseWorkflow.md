---
layout: default
title: CaseWorkflow
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflow

A case workflow: the container that defines how cases raised from one entity analysis model are presented and worked, including the statuses, actions, filters, forms, macros and displays that hang from it. This is the workflow definition, not a case itself, and it carries no CaseKey or CaseKeyValue of its own -- that identity lives on Case, one row per actual case, each pointing back here by CaseWorkflowGuid.

The CaseWorkflow table is in the Case Workflows area of the database schema and has 49 columns.

Dynamic SQL may read the CaseWorkflow table.

## CaseWorkflow columns

CaseWorkflow: columns 1 to 25 of 49.

```sql
CREATE TABLE "CaseWorkflow" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "TenantRegistryId" integer,
    "CaseStatusId" integer,
    -- Carried from the baseline schema and dead: no code path reads or writes it. The statuses a workflow offers are rows in CaseWorkflowStatus, keyed by CaseWorkflowId, and a case holds its own status as Case.CaseWorkflowStatusId.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "EnableVisualisation" smallint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "EntityAnalysisModelId" integer,
    "Version" integer,
    "InheritedId" integer,
    "Guid" uuid,
    "ImportId" integer,
    "VisualisationRegistryGuid" uuid,
    "ValueField" text,
    -- Name of the field in the case payload that holds the money involved, such as Amount. The case risk impact reads it to place the case in a money band; null means the workflow has no money measure and impact rests on typology alone.
    "TypologySeverityId" smallint DEFAULT (3) NOT NULL,
    -- How severe cases of this workflow are by nature, the typology component of case risk impact. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. A terrorist financing workflow is 5, structuring 3, low-value first-party fraud 2.
    "FirstViewTargetMinutes" integer,
    -- Calculated by the application from FirstViewTargetInterval and FirstViewTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before anyone first looks at it. Null means no target. Measured from case creation to the first peek, skim or fetch.
    "OwnershipTargetMinutes" integer,
    -- Calculated by the application from OwnershipTargetInterval and OwnershipTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before someone takes ownership by locking it. Null means no target. Measured from case creation to the first lock.
    "ResolutionTargetMinutes" integer
    -- Calculated by the application from ResolutionTargetInterval and ResolutionTargetValue on every write; kept for queries. Service level: the most minutes a case may stay open from creation to closure. Null means no target.
);
COMMENT ON TABLE "CaseWorkflow" IS 'A case workflow: the container that defines how cases raised from one entity analysis model are presented and worked, including the statuses, actions, filters, forms, macros and displays that hang from it. This is the workflow definition, not a case itself, and it carries no CaseKey or CaseKeyValue of its own -- that identity lives on Case, one row per actual case, each pointing back here by CaseWorkflowGuid.';
```

CaseWorkflow: columns 26 to 49 of 49.

```sql
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskKappa" double precision;
-- Case ranking: damping applied to every piece of evidence moving a case likelihood, between 0 and 1. Null uses the environment default CaseRiskKappa.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskRho" double precision;
-- Case ranking: the weight, between 0 and 1, given to evidence that shares inputs with stronger evidence. Null uses the environment default CaseRiskRho.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskPriorStrength" double precision;
-- Case ranking: how many imaginary cases at the prior base rate pull every estimate towards it. Null uses the environment default CaseRiskPriorStrength.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskBaseRatePrior" double precision;
-- Case ranking: the confirmed rate assumed before the workflow has closed cases with outcomes, between 0.001 and 0.999. Null uses the environment default CaseRiskBaseRatePrior.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskDeadlineLaneDays" integer;
-- Calculated by the application from RiskDeadlineLaneInterval and RiskDeadlineLaneValue on every write; kept for queries. Case ranking: how many days before a diary deadline a case moves into the deadline near lane. Null uses the environment default CaseRiskDeadlineLaneDays.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskKeyHistoryHalfLifeDays" double precision;
-- Calculated by the application from RiskKeyHistoryHalfLifeInterval and RiskKeyHistoryHalfLifeValue on every write; kept for queries. Case ranking: the age in days at which earlier closed cases on the same case key count for half as much. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskImpactWeights" character varying(200);
-- Case ranking: five increasing comma separated weights, one per impact band from Minimal to Severe, multiplying likelihood into expected harm. Null uses the environment default CaseRiskImpactWeights.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskMoneyBands" character varying(200);
-- Case ranking: four increasing comma separated case values that separate the five money bands of impact. Null uses the environment default CaseRiskMoneyBands.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskQaSampleRate" double precision;
-- Case ranking: the share, from 0 to 0.5, of the workflow's low-priority cases picked at random for a quality review. 0 turns sampling off. Null uses the environment default CaseRiskQaSampleRate.
ALTER TABLE "CaseWorkflow" ADD COLUMN "DailyGoal" integer;
-- How many cases each analyst aims to close in a UTC day, from 1 to 1000. It drives the daily progress ring and the streak of days the goal was met on the Cases page. Null means no goal, and a streak is then a run of days with at least one case closed.
ALTER TABLE "CaseWorkflow" ADD COLUMN "EnableNarrative" smallint;
-- When 1, the background job writes an AskJooby narrative note for each open Case in this workflow, about hourly, whenever the case facts have changed since the last one.
ALTER TABLE "CaseWorkflow" ADD COLUMN "GraphRegistryGuid" uuid;
-- The GraphRegistry whose network is shown on cases of this workflow, seeded by the case key. Required when EnableGraph is 1.
ALTER TABLE "CaseWorkflow" ADD COLUMN "EnableGraph" smallint;
-- 1 when the case page shows the Network section for cases of this workflow.
ALTER TABLE "CaseWorkflow" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Case Workflow is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "CaseWorkflow" ADD COLUMN "FirstViewTargetInterval" text;
-- Unit of the first view target: n minutes, h hours, d days. Read with FirstViewTargetValue.
ALTER TABLE "CaseWorkflow" ADD COLUMN "FirstViewTargetValue" integer;
-- How many FirstViewTargetInterval units the first view target lasts. Null means no target.
ALTER TABLE "CaseWorkflow" ADD COLUMN "OwnershipTargetInterval" text;
-- Unit of the ownership target: n minutes, h hours, d days. Read with OwnershipTargetValue.
ALTER TABLE "CaseWorkflow" ADD COLUMN "OwnershipTargetValue" integer;
-- How many OwnershipTargetInterval units the ownership target lasts. Null means no target.
ALTER TABLE "CaseWorkflow" ADD COLUMN "ResolutionTargetInterval" text;
-- Unit of the resolution target: n minutes, h hours, d days. Read with ResolutionTargetValue.
ALTER TABLE "CaseWorkflow" ADD COLUMN "ResolutionTargetValue" integer;
-- How many ResolutionTargetInterval units the resolution target lasts. Null means no target.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskDeadlineLaneInterval" text;
-- Unit of the deadline near window: d days, m months of 30 days, y years of 365 days. Read with RiskDeadlineLaneValue.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskDeadlineLaneValue" integer;
-- How many RiskDeadlineLaneInterval units the deadline near window lasts. Null uses the environment default CaseRiskDeadlineLaneDays.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskKeyHistoryHalfLifeInterval" text;
-- Unit of the key history half life: h hours, d days, m months of 30 days, y years of 365 days. Read with RiskKeyHistoryHalfLifeValue.
ALTER TABLE "CaseWorkflow" ADD COLUMN "RiskKeyHistoryHalfLifeValue" integer;
-- How many RiskKeyHistoryHalfLifeInterval units the key history half life lasts. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.
```

CaseWorkflow: constraints.

```sql
ALTER TABLE "CaseWorkflow" ADD CONSTRAINT "PK_CaseWorkflow" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflow" ADD CONSTRAINT "FK_CaseWorkflow_EntityAnalysisModelId_EntityAnalysisModel_Id" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "CaseWorkflow" ADD CONSTRAINT "FK_CaseWorkflow_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
ALTER TABLE "CaseWorkflow" ADD CONSTRAINT "FK_CaseWorkflow_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id");
```

## CaseWorkflow indexes

```sql
CREATE INDEX "IX_CaseWorkflow_EntityAnalysisModelId_Deleted" ON "CaseWorkflow" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_CaseWorkflow_Guid" ON "CaseWorkflow" USING btree ("Guid");
CREATE INDEX "IX_CaseWorkflow_ImportId" ON "CaseWorkflow" USING btree ("ImportId");
CREATE INDEX "IX_CaseWorkflow_VisualisationRegistryGuid" ON "CaseWorkflow" USING btree ("VisualisationRegistryGuid");
CREATE UNIQUE INDEX "UX_CaseWorkflow_EntityAnalysisModelId_Name" ON "CaseWorkflow" USING btree ("EntityAnalysisModelId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## CaseWorkflow relationships

The CaseWorkflow table joins to these tables:

```text
"CaseWorkflow"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflow"."ImportId" = "Import"."Id" (declared, many to zero or one)
"CaseWorkflow"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the CaseWorkflow table:

```text
"CaseSearchFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to one, "CaseSearchFilter" not readable by dynamic SQL)
"CaseWorkflowAction"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowActionVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowDisplay"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowDisplayVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowFilter"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowFilterVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowForm"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowFormVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowMacro"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowMacroVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowStatus"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowStatusVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
"CaseWorkflowVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowXPath"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowXPathVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (by name, many to zero or one)
```

The CaseWorkflow table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"CaseWorkflow"."Guid" = "Case"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflow"."Guid" = "SessionCaseJournal"."CaseWorkflowGuid" (mapped in code, no cardinality stated, direction unknown)
"CaseWorkflowRole"."CaseWorkflowGuid" = "CaseWorkflow"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the CaseWorkflow table shows it with 8 of the 22 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseSearchFilter["CaseSearchFilter (not readable by dynamic SQL)"] {
        int CaseWorkflowId FK
    }
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowAction {
        int CaseWorkflowId FK
    }
    CaseWorkflowDisplay {
        int CaseWorkflowId FK
    }
    CaseWorkflowFilter {
        int CaseWorkflowId FK
    }
    CaseWorkflowForm {
        int CaseWorkflowId FK
    }
    CaseWorkflowMacro {
        int CaseWorkflowId FK
    }
    CaseWorkflowStatus {
        int CaseWorkflowId FK
    }
    CaseWorkflowVersion {
        int CaseWorkflowId FK
    }
    CaseSearchFilter }o--|| CaseWorkflow : "CaseWorkflowId = Id, declared, not readable by dynamic SQL"
    CaseWorkflowAction }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowDisplay }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowFilter }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowForm }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowMacro }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowStatus }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowVersion }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
```

The diagram does not draw the other 14 related tables of the CaseWorkflow table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseSearchFilter". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflow code

The CaseWorkflow table is mapped by the class `Jube.Data.Poco.CaseWorkflow` in `Jube.Data/Poco/CaseWorkflow.cs`.
