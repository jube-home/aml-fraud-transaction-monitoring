---
layout: default
title: EntityAnalysisModelHttpAdaptation
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelHttpAdaptation

An external HTTP call made during invocation whose response becomes a named value rules may predicate on, ordered by Priority.

The EntityAnalysisModelHttpAdaptation table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may not read the EntityAnalysisModelHttpAdaptation table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelHttpAdaptation columns

```sql
CREATE TABLE "EntityAnalysisModelHttpAdaptation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "Name" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "InheritedId" integer,
    "ResponsePayload" smallint,
    -- Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.
    "ReportTable" smallint,
    -- Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.
    "HttpEndpoint" text,
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Priority" double precision,
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Http Adaptation is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "MonitoringThreshold" double precision,
    -- The score at or above which this adaptation's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved.
    CONSTRAINT "PK_EntityAnalysisModelHttpAdaptation" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelHttpAdaptation_EntityAnalysisModelId_Enti" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelHttpAdaptation_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelHttpAdaptation" IS 'An external HTTP call made during invocation whose response becomes a named value rules may predicate on, ordered by Priority.';
```

## EntityAnalysisModelHttpAdaptation indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelHttpAdaptation_EntityAnalysisModelId_Dele" ON "EntityAnalysisModelHttpAdaptation" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelHttpAdaptation_Guid" ON "EntityAnalysisModelHttpAdaptation" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelHttpAdaptation_ImportId" ON "EntityAnalysisModelHttpAdaptation" USING btree ("ImportId");
```

## EntityAnalysisModelHttpAdaptation relationships

The EntityAnalysisModelHttpAdaptation table joins to these tables:

```text
"EntityAnalysisModelHttpAdaptation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptation"."ImportId" = "Import"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModelHttpAdaptation table:

```text
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelHttpAdaptationId" = "EntityAnalysisModelHttpAdaptation"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelHttpAdaptation table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelHttpAdaptation["EntityAnalysisModelHttpAdaptation (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId FK
    }
    EntityAnalysisModelHttpAdaptationVersion["EntityAnalysisModelHttpAdaptationVersion (not readable by dynamic SQL)"] {
        int EntityAnalysisModelHttpAdaptationId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelHttpAdaptation }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptation }o--o| Import : "ImportId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptationVersion }o--o| EntityAnalysisModelHttpAdaptation : "EntityAnalysisModelHttpAdaptationId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelHttpAdaptation", "EntityAnalysisModelHttpAdaptationVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelHttpAdaptation code

The EntityAnalysisModelHttpAdaptation table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelHttpAdaptation` in `Jube.Data/Poco/EntityAnalysisModelHttpAdaptation.cs`.
