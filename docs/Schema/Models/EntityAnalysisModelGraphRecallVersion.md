---
layout: default
title: EntityAnalysisModelGraphRecallVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelGraphRecallVersion

Version history of EntityAnalysisModelGraphRecall, one row per saved change.

The EntityAnalysisModelGraphRecallVersion table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may not read the EntityAnalysisModelGraphRecallVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelGraphRecallVersion columns

```sql
CREATE TABLE "EntityAnalysisModelGraphRecallVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelGraphRecallId" integer NOT NULL,
    -- The row this earlier state belongs to, matching EntityAnalysisModelGraphRecall.Id.
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model the graph recall belongs to, matching EntityAnalysisModel.Id.
    "Name" text NOT NULL,
    -- The entity name used in rules as Graph.{Name}; unique within the model, identifier-safe.
    "RequestXPathName" text NOT NULL,
    -- The model request XPath (flagged Report Table) whose value identifies the entity.
    "NodeKey" text,
    -- The graph node key the value is filed under when it differs from the field name, as GraphRegistryEdge.ToNodeKey; null means the field name.
    "GraphRegistryGuid" uuid,
    -- The Graph Registry whose edge definitions scope the edge facts against the counterpart; null uses every active definition of the tenant.
    "CounterpartName" text,
    -- The name of another entity of the same model this one is paired with for edge facts and bridge detection; joins are explicit, never guessed.
    "ResponsePayload" smallint DEFAULT (0) NOT NULL,
    -- When 1 the entity object is returned in the response JSON under Graph.
    "ReportTable" smallint DEFAULT (1) NOT NULL,
    -- When 1 the entity object is written into the archive JSON for reporting and training.
    "Active" smallint DEFAULT (0) NOT NULL,
    "Locked" smallint DEFAULT (0) NOT NULL,
    "Version" integer,
    "Guid" uuid,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Description" character varying(500),
    -- The Description the Graph Recall carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelGraphRecall.
    CONSTRAINT "EntityAnalysisModelGraphRecallVersion_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelGraphRecallVersion" IS 'Version history of EntityAnalysisModelGraphRecall, one row per saved change.';
```

## EntityAnalysisModelGraphRecallVersion indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelGraphRecallVersion_Parent" ON "EntityAnalysisModelGraphRecallVersion" USING btree ("EntityAnalysisModelGraphRecallId");
```

## EntityAnalysisModelGraphRecallVersion relationships

The EntityAnalysisModelGraphRecallVersion table joins to these tables:

```text
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelGraphRecallId" = "EntityAnalysisModelGraphRecall"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelGraphRecallVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelGraphRecall["EntityAnalysisModelGraphRecall (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelGraphRecallVersion["EntityAnalysisModelGraphRecallVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelGraphRecallId
        int EntityAnalysisModelId
    }
    EntityAnalysisModelGraphRecallVersion }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelGraphRecallVersion }o..|| EntityAnalysisModelGraphRecall : "EntityAnalysisModelGraphRecallId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelGraphRecall", "EntityAnalysisModelGraphRecallVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelGraphRecallVersion code

The EntityAnalysisModelGraphRecallVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelGraphRecallVersion` in `Jube.Data/Poco/EntityAnalysisModelGraphRecallVersion.cs`.
