---
layout: default
title: EntityAnalysisModelHttpAdaptationVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelHttpAdaptationVersion

Audit history for EntityAnalysisModelHttpAdaptation. On update the superseded EntityAnalysisModelHttpAdaptation row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelHttpAdaptationId points back at the live row. See EntityAnalysisModelHttpAdaptation for what the columns mean.

The EntityAnalysisModelHttpAdaptationVersion table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may not read the EntityAnalysisModelHttpAdaptationVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelHttpAdaptationVersion columns

```sql
CREATE TABLE "EntityAnalysisModelHttpAdaptationVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelHttpAdaptationId" integer,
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
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Priority" double precision,
    "Description" character varying(500),
    -- The Description the Http Adaptation carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelHttpAdaptation.
    "MonitoringThreshold" double precision,
    -- The monitoring threshold of this version.
    CONSTRAINT "PK_EntityAnalysisModelHttpAdaptationVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelHttpAdaptationVersion_EntityAnalysisModel" FOREIGN KEY ("EntityAnalysisModelHttpAdaptationId") REFERENCES "EntityAnalysisModelHttpAdaptation" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelHttpAdaptationVersion" IS 'Audit history for EntityAnalysisModelHttpAdaptation. On update the superseded EntityAnalysisModelHttpAdaptation row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelHttpAdaptationId points back at the live row. See EntityAnalysisModelHttpAdaptation for what the columns mean.';
```

## EntityAnalysisModelHttpAdaptationVersion indexes

The EntityAnalysisModelHttpAdaptationVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelHttpAdaptationVersion relationships

The EntityAnalysisModelHttpAdaptationVersion table joins to these tables:

```text
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL)
"EntityAnalysisModelHttpAdaptationVersion"."EntityAnalysisModelHttpAdaptationId" = "EntityAnalysisModelHttpAdaptation"."Id" (declared, many to zero or one, "EntityAnalysisModelHttpAdaptationVersion" not readable by dynamic SQL, "EntityAnalysisModelHttpAdaptation" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelHttpAdaptationVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelHttpAdaptation["EntityAnalysisModelHttpAdaptation (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelHttpAdaptationVersion["EntityAnalysisModelHttpAdaptationVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelHttpAdaptationId FK
        int EntityAnalysisModelId
    }
    EntityAnalysisModelHttpAdaptationVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelHttpAdaptationVersion }o--o| EntityAnalysisModelHttpAdaptation : "EntityAnalysisModelHttpAdaptationId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelHttpAdaptation", "EntityAnalysisModelHttpAdaptationVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelHttpAdaptationVersion code

The EntityAnalysisModelHttpAdaptationVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelHttpAdaptationVersion` in `Jube.Data/Poco/EntityAnalysisModelHttpAdaptationVersion.cs`.
