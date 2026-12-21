---
layout: default
title: ExhaustiveSearchInstanceVersion
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceVersion

Audit history for ExhaustiveSearchInstance. On update the superseded ExhaustiveSearchInstance row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. ExhaustiveSearchInstanceId points back at the live row. See ExhaustiveSearchInstance for what the columns mean.

The ExhaustiveSearchInstanceVersion table is in the Exhaustive area of the database schema and has 47 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceVersion table.

## ExhaustiveSearchInstanceVersion columns

ExhaustiveSearchInstanceVersion: columns 1 to 24 of 47.

```sql
CREATE TABLE "ExhaustiveSearchInstanceVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceId" integer,
    "CreatedDate" timestamp without time zone,
    "EntityAnalysisModelId" integer,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" smallint,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "ModelsSinceBest" integer,
    "Guid" uuid,
    "Name" text,
    "Anomaly" smallint,
    "Filter" smallint,
    "AnomalyProbability" double precision,
    "FilterJson" jsonb,
    "FilterSql" text,
    "FilterTokens" jsonb,
    "StatusId" smallint,
    -- How far the training run has got, counting up through the pipeline. 0=Awaiting Server, 1=Query for base case data, 2=Calculating statistics for base case, 3=Normalising data for unsupervised learning, 4=Unsupervised training, 5=Unsupervised training recall, 6=Unsupervised training statistics creation, 7=Query for class filter data, 8=Statistics for class filter data, 9=Shuffling data, 10=Normalising data, 11=Over sampling or symmetric sampling, 12=Storing final data, 13=Correlation analysis, 14=Multicollinearity analysis, 15=Supervised learning, 16=Finished, 17=Finished no class available, 18=Stopping, 19=Stopped, 20=No data found for the configured data source. 16, 17, 19, 20 and anything above 20 are terminal; a run is only picked up by a server while it is still 0. Performance charts are only meaningful from 14 onwards.
    "Models" integer,
    "Score" double precision,
    "TopologyComplexity" double precision,
    "CompletedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "Object" bytea
);
COMMENT ON TABLE "ExhaustiveSearchInstanceVersion" IS 'Audit history for ExhaustiveSearchInstance. On update the superseded ExhaustiveSearchInstance row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. ExhaustiveSearchInstanceId points back at the live row. See ExhaustiveSearchInstance for what the columns mean.';
```

ExhaustiveSearchInstanceVersion: columns 25 to 47 of 47.

```sql
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "Deleted" smallint;
-- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "DeletedUser" text;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "CreatedUser" text;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "Version" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "InheritedId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "AnomalyAlgorithmId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "AnomalyParametersJson" text;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Exhaustive Search Instance carried at the moment this superseded version was copied out of the live row in ExhaustiveSearchInstance.
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "AnomalyReportJson" text;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "BaseRate" double precision;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "Bootstrap" smallint;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "BootstrapMethod" character varying(64);
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "BootstrapRowsAdded" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "BootstrapTo" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "BootstrapWeightFactor" double precision;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "CalibrationMethodId" smallint;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "CategoricalOptionsJson" text;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "ChallengerModelBaseProbability" double precision;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "DataSourceId" smallint;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "ExhaustiveInstanceCsvId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "ExhaustiveInstanceJsonId" integer;
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD COLUMN "MonitoringThreshold" double precision;
-- The monitoring threshold of this version.
```

ExhaustiveSearchInstanceVersion: constraints.

```sql
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD CONSTRAINT "PK_ExhaustiveSearchInstanceVersion" PRIMARY KEY ("Id");
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD CONSTRAINT "FK_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId_Entity" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "ExhaustiveSearchInstanceVersion" ADD CONSTRAINT "FK_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId_E" FOREIGN KEY ("ExhaustiveSearchInstanceId") REFERENCES "ExhaustiveSearchInstance" ("Id");
```

## ExhaustiveSearchInstanceVersion indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceVersion_EntityAnalysisModelId" ON "ExhaustiveSearchInstanceVersion" USING btree ("EntityAnalysisModelId");
CREATE INDEX "IX_ExhaustiveSearchInstanceVersion_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceVersion" USING btree ("ExhaustiveSearchInstanceId");
```

## ExhaustiveSearchInstanceVersion relationships

The ExhaustiveSearchInstanceVersion table joins to these tables:

```text
"ExhaustiveSearchInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceVersion table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    ExhaustiveInstanceCsv["ExhaustiveInstanceCsv (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceJson["ExhaustiveInstanceJson (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveSearchInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceVersion {
        int Id PK
        int ExhaustiveSearchInstanceId FK
        int EntityAnalysisModelId FK
        int ExhaustiveInstanceCsvId
        int ExhaustiveInstanceJsonId
    }
    ExhaustiveSearchInstanceVersion }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, by name, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, by name, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceCsv", "ExhaustiveInstanceJson". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveSearchInstanceVersion code

The ExhaustiveSearchInstanceVersion table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceVersion` in `Jube.Data/Poco/ExhaustiveSearchInstanceVersion.cs`.
