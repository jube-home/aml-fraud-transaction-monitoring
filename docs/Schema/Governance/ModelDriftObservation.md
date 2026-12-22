---
layout: default
title: ModelDriftObservation
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ModelDriftObservation

One drift check of one live score of one model: how far the distribution of the score in the recent window has moved from the distribution in the baseline window before it, measured as the population stability index (PSI).

The ModelDriftObservation table is in the Governance area of the database schema and has 17 columns.

Dynamic SQL may not read the ModelDriftObservation table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ModelDriftObservation columns

```sql
CREATE TABLE "ModelDriftObservation" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model whose score was checked, matching EntityAnalysisModel.Id.
    "SourceId" smallint NOT NULL,
    -- Enumeration (ModelDriftSource): 1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 4 Response elevation, 5 Activation rule fired, where the score is 1 for a transaction that matched the rule and 0 for one that did not.
    "ScoreName" character varying(500) NOT NULL,
    -- The name of the model score as archived with each transaction.
    "ObservedDate" timestamp without time zone NOT NULL,
    -- When the drift check ran (UTC).
    "BaselineCount" integer NOT NULL,
    -- How many archived scores made up the baseline window.
    "CurrentCount" integer NOT NULL,
    -- How many archived scores made up the recent window.
    "Psi" double precision NOT NULL,
    -- Population stability index of the recent window against the baseline, over equal-frequency bins of the baseline. Under 0.1 is stable, 0.1 to 0.25 moderate drift, over 0.25 significant drift.
    "StatusId" smallint NOT NULL,
    -- Enumeration (ModelDriftStatus): 1 Stable, 2 Moderate, 3 Significant.
    "ModelKindId" smallint,
    -- Enumeration (ScoringModelKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation. The kind of model that produced the score; null when it could not be identified.
    "ModelGuid" uuid,
    -- Guid of the model that produced the score, so that a renamed model keeps its history.
    "ModelVersion" integer,
    -- The live version of that model when the check ran.
    "FixedBaselineFromDate" timestamp without time zone,
    -- UTC. Start of the fixed baseline, being the approval of the live version. The fixed baseline runs for the length of the baseline window from here.
    "FixedBaselineCount" integer,
    -- How many archived scores made up the fixed baseline. Null until a full window has passed since approval.
    "FixedPsi" double precision,
    -- Population stability index of the recent window against the fixed baseline of the live version.
    "FixedStatusId" smallint,
    -- Enumeration (ModelDriftStatus) of FixedPsi: 1 Stable, 2 Moderate, 3 Significant.
    CONSTRAINT "PK_ModelDriftObservation" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ModelDriftObservation" IS 'One drift check of one live score of one model: how far the distribution of the score in the recent window has moved from the distribution in the baseline window before it, measured as the population stability index (PSI).';
```

## ModelDriftObservation indexes

```sql
CREATE INDEX "IX_ModelDriftObservation_ModelGuid" ON "ModelDriftObservation" USING btree ("ModelGuid", "SourceId", "ObservedDate" DESC);
CREATE INDEX "IX_ModelDriftObservation_ObservedDate" ON "ModelDriftObservation" USING btree ("ObservedDate");
CREATE INDEX "IX_ModelDriftObservation_Score" ON "ModelDriftObservation" USING btree ("EntityAnalysisModelId", "SourceId", "ScoreName", "ObservedDate" DESC);
```

## ModelDriftObservation relationships

The ModelDriftObservation table joins to these tables:

```text
"ModelDriftObservation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL)
"ModelDriftObservation"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ModelDriftObservation table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    ModelDriftObservation["ModelDriftObservation (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ModelDriftObservation }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    ModelDriftObservation }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ModelDriftObservation", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ModelDriftObservation code

The ModelDriftObservation table is mapped by the class `Jube.Data.Poco.ModelDriftObservation` in `Jube.Data/Poco/ModelDriftObservation.cs`.
