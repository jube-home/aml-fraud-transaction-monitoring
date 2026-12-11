---
layout: default
title: ExhaustiveSearchInstance
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstance

One Exhaustive model: a neural network searched for automatically over the model's own data, carrying where its training data comes from, the filter and anomaly settings it was given, how far training has got and the score of the best topology found. The fitted network is in ExhaustiveSearchInstancePromotedTrialInstance.

The ExhaustiveSearchInstance table is in the Exhaustive area of the database schema and has 47 columns.

Dynamic SQL may read the ExhaustiveSearchInstance table.

## ExhaustiveSearchInstance columns

ExhaustiveSearchInstance: columns 1 to 24 of 47.

```sql
CREATE TABLE "ExhaustiveSearchInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Object" bytea,
    "Deleted" smallint
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
);
COMMENT ON TABLE "ExhaustiveSearchInstance" IS 'One Exhaustive model: a neural network searched for automatically over the model''s own data, carrying where its training data comes from, the filter and anomaly settings it was given, how far training has got and the score of the best topology found. The fitted network is in ExhaustiveSearchInstancePromotedTrialInstance.';
```

ExhaustiveSearchInstance: columns 25 to 47 of 47.

```sql
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "DeletedUser" text;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "DeletedDate" timestamp without time zone;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "CreatedUser" text;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "Version" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "InheritedId" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "ImportId" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "AnomalyAlgorithmId" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "AnomalyParametersJson" text;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "AnomalyReportJson" text;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "CategoricalOptionsJson" text;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "BaseRate" double precision;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "CalibrationMethodId" smallint;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "Bootstrap" smallint DEFAULT (1);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "BootstrapRowsAdded" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "BootstrapMethod" character varying(64);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "BootstrapTo" integer DEFAULT (30000);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "BootstrapWeightFactor" double precision DEFAULT (1);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "ChallengerModelBaseProbability" double precision DEFAULT (0.1);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "DataSourceId" smallint DEFAULT (0);
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "ExhaustiveInstanceCsvId" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "ExhaustiveInstanceJsonId" integer;
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Exhaustive Search Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "ExhaustiveSearchInstance" ADD COLUMN "MonitoringThreshold" double precision;
-- The score at or above which this Exhaustive Adaptation's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved.
```

ExhaustiveSearchInstance: constraints.

```sql
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "PK_ExhaustiveSearchInstance" PRIMARY KEY ("Id");
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "FK_ESI_InstanceCsv" FOREIGN KEY ("ExhaustiveInstanceCsvId") REFERENCES "ExhaustiveInstanceCsv" ("Id");
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "FK_ESI_InstanceJson" FOREIGN KEY ("ExhaustiveInstanceJsonId") REFERENCES "ExhaustiveInstanceJson" ("Id");
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "FK_ExhaustiveSearchInstance_EntityAnalysisModelId_EntityAnalysi" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id");
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "FK_ExhaustiveSearchInstance_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
ALTER TABLE "ExhaustiveSearchInstance" ADD CONSTRAINT "CK_ESI_DatasetReference" CHECK ((COALESCE("DataSourceId", 0) = 2 AND (("ExhaustiveInstanceCsvId" IS NOT NULL)::int + ("ExhaustiveInstanceJsonId" IS NOT NULL)::int) = 1) OR (COALESCE("DataSourceId", 0) <> 2 AND "ExhaustiveInstanceCsvId" IS NULL AND "ExhaustiveInstanceJsonId" IS NULL));
```

## ExhaustiveSearchInstance indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstance_EntityAnalysisModelId_Deleted" ON "ExhaustiveSearchInstance" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_ExhaustiveSearchInstance_ExhaustiveInstanceCsvId" ON "ExhaustiveSearchInstance" USING btree ("ExhaustiveInstanceCsvId");
CREATE INDEX "IX_ExhaustiveSearchInstance_ExhaustiveInstanceJsonId" ON "ExhaustiveSearchInstance" USING btree ("ExhaustiveInstanceJsonId");
CREATE INDEX "IX_ExhaustiveSearchInstance_Guid" ON "ExhaustiveSearchInstance" USING btree ("Guid");
CREATE INDEX "IX_ExhaustiveSearchInstance_ImportId" ON "ExhaustiveSearchInstance" USING btree ("ImportId");
```

## ExhaustiveSearchInstance relationships

The ExhaustiveSearchInstance table joins to these tables:

```text
"ExhaustiveSearchInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstance"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the ExhaustiveSearchInstance table:

```text
"ExhaustiveSearchInstanceCategoricalField"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceData"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstance"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstance table shows it with 8 of the 9 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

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
        int EntityAnalysisModelId FK
        int ExhaustiveInstanceCsvId FK
        int ExhaustiveInstanceJsonId FK
    }
    ExhaustiveSearchInstanceCategoricalField {
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstanceData {
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstanceTrialInstance {
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstanceVariable {
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstanceVersion {
        int ExhaustiveSearchInstanceId FK
    }
    ExhaustiveSearchInstance }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceCsv : "ExhaustiveInstanceCsvId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceJson : "ExhaustiveInstanceJsonId = Id, declared, not readable by dynamic SQL"
    ExhaustiveSearchInstanceCategoricalField }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceData }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceTrialInstance }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceVersion }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
```

The diagram does not draw the other 1 related table of the ExhaustiveSearchInstance table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceCsv", "ExhaustiveInstanceJson". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveSearchInstance code

The ExhaustiveSearchInstance table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstance` in `Jube.Data/Poco/ExhaustiveSearchInstance.cs`.
