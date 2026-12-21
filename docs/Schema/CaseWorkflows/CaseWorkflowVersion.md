---
layout: default
title: CaseWorkflowVersion
parent: Case Workflows Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseWorkflowVersion

Audit history for CaseWorkflow. On update the superseded CaseWorkflow row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowId points back at the live row. See CaseWorkflow for what the columns mean.

The CaseWorkflowVersion table is in the Case Workflows area of the database schema and has 50 columns.

Dynamic SQL may read the CaseWorkflowVersion table.

## CaseWorkflowVersion columns

CaseWorkflowVersion: columns 1 to 25 of 50.

```sql
CREATE TABLE "CaseWorkflowVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseWorkflowId" integer,
    "Name" text,
    "TenantRegistryId" integer,
    "CaseStatusId" integer,
    -- Carried from the baseline schema and dead: no code path reads or writes it. The statuses a workflow offers are rows in CaseWorkflowStatus, keyed by CaseWorkflowId, and a case holds its own status as Case.CaseWorkflowStatusId.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "EnableVisualisation" smallint,
    "VisualisationRegistryId" integer,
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
    "ValueField" text,
    -- Version history copy of CaseWorkflow.ValueField.
    "TypologySeverityId" smallint DEFAULT (3) NOT NULL,
    -- Version history copy of CaseWorkflow.TypologySeverityId. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe.
    "FirstViewTargetMinutes" integer,
    -- Version history copy of CaseWorkflow.FirstViewTargetMinutes.
    "OwnershipTargetMinutes" integer,
    -- Version history copy of CaseWorkflow.OwnershipTargetMinutes.
    "ResolutionTargetMinutes" integer
    -- Version history copy of CaseWorkflow.ResolutionTargetMinutes.
);
COMMENT ON TABLE "CaseWorkflowVersion" IS 'Audit history for CaseWorkflow. On update the superseded CaseWorkflow row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. CaseWorkflowId points back at the live row. See CaseWorkflow for what the columns mean.';
```

CaseWorkflowVersion: columns 26 to 50 of 50.

```sql
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskKappa" double precision;
-- Version history copy of CaseWorkflow.RiskKappa.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskRho" double precision;
-- Version history copy of CaseWorkflow.RiskRho.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskPriorStrength" double precision;
-- Version history copy of CaseWorkflow.RiskPriorStrength.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskBaseRatePrior" double precision;
-- Version history copy of CaseWorkflow.RiskBaseRatePrior.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskDeadlineLaneDays" integer;
-- Version history copy of CaseWorkflow.RiskDeadlineLaneDays.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskKeyHistoryHalfLifeDays" double precision;
-- Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeDays.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskImpactWeights" character varying(200);
-- Version history copy of CaseWorkflow.RiskImpactWeights.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskMoneyBands" character varying(200);
-- Version history copy of CaseWorkflow.RiskMoneyBands.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskQaSampleRate" double precision;
-- Version history copy of CaseWorkflow.RiskQaSampleRate.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "DailyGoal" integer;
-- Version history copy of CaseWorkflow.DailyGoal.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "EnableNarrative" smallint;
-- Version history copy of CaseWorkflow.EnableNarrative.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "GraphRegistryGuid" uuid;
-- Version history copy of CaseWorkflow.GraphRegistryGuid.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "EnableGraph" smallint;
-- Version history copy of CaseWorkflow.EnableGraph.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Case Workflow carried at the moment this superseded version was copied out of the live row in CaseWorkflow.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "VisualisationRegistryGuid" uuid;
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "FirstViewTargetInterval" text;
-- Version history copy of CaseWorkflow.FirstViewTargetInterval.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "FirstViewTargetValue" integer;
-- Version history copy of CaseWorkflow.FirstViewTargetValue.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "OwnershipTargetInterval" text;
-- Version history copy of CaseWorkflow.OwnershipTargetInterval.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "OwnershipTargetValue" integer;
-- Version history copy of CaseWorkflow.OwnershipTargetValue.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "ResolutionTargetInterval" text;
-- Version history copy of CaseWorkflow.ResolutionTargetInterval.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "ResolutionTargetValue" integer;
-- Version history copy of CaseWorkflow.ResolutionTargetValue.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskDeadlineLaneInterval" text;
-- Version history copy of CaseWorkflow.RiskDeadlineLaneInterval.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskDeadlineLaneValue" integer;
-- Version history copy of CaseWorkflow.RiskDeadlineLaneValue.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskKeyHistoryHalfLifeInterval" text;
-- Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeInterval.
ALTER TABLE "CaseWorkflowVersion" ADD COLUMN "RiskKeyHistoryHalfLifeValue" integer;
-- Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeValue.
```

CaseWorkflowVersion: constraints.

```sql
ALTER TABLE "CaseWorkflowVersion" ADD CONSTRAINT "PK_CaseWorkflowVersion" PRIMARY KEY ("Id");
ALTER TABLE "CaseWorkflowVersion" ADD CONSTRAINT "FK_CaseWorkflowVersion_CaseWorkflowId_CaseWorkflow_Id" FOREIGN KEY ("CaseWorkflowId") REFERENCES "CaseWorkflow" ("Id");
ALTER TABLE "CaseWorkflowVersion" ADD CONSTRAINT "FK_CaseWorkflowVersion_EntityAnalysisModelId_EntityAnalysisMode" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "CaseWorkflowVersion" ADD CONSTRAINT "FK_CaseWorkflowVersion_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id");
```

## CaseWorkflowVersion indexes

```sql
CREATE INDEX "IX_CaseWorkflowVersion_CaseWorkflowId" ON "CaseWorkflowVersion" USING btree ("CaseWorkflowId");
```

## CaseWorkflowVersion relationships

The CaseWorkflowVersion table joins to these tables:

```text
"CaseWorkflowVersion"."CaseWorkflowId" = "CaseWorkflow"."Id" (declared, many to zero or one)
"CaseWorkflowVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"CaseWorkflowVersion"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"CaseWorkflowVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
```

The diagram of the CaseWorkflowVersion table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflow {
        int Id PK
    }
    CaseWorkflowVersion {
        int Id PK
        int CaseWorkflowId FK
        int TenantRegistryId FK
        int VisualisationRegistryId
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModel {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
    }
    CaseWorkflowVersion }o--o| CaseWorkflow : "CaseWorkflowId = Id, declared"
    CaseWorkflowVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    CaseWorkflowVersion }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    CaseWorkflowVersion }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseWorkflowVersion code

The CaseWorkflowVersion table is mapped by the class `Jube.Data.Poco.CaseWorkflowVersion` in `Jube.Data/Poco/CaseWorkflowVersion.cs`.
