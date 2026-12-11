---
layout: default
title: EntityAnalysisModelGraphRecall
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelGraphRecall

An entity a model recalls from the graph at invocation: the payload field whose value names a graph node, read as a typed object under Graph.{Name} in rules (distances to confirmed cases and to tags, hub flag, degrees, community rate, centralities, pattern membership and, against a named counterpart entity, the edge facts). The HTTP Adaptation twin for the network graph.

The EntityAnalysisModelGraphRecall table is in the Models area of the database schema and has 22 columns.

Dynamic SQL may not read the EntityAnalysisModelGraphRecall table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelGraphRecall columns

```sql
CREATE TABLE "EntityAnalysisModelGraphRecall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Guid" uuid DEFAULT (gen_random_uuid()) NOT NULL,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "ImportId" integer,
    -- The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Graph Recall is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    CONSTRAINT "EntityAnalysisModelGraphRecall_pkey" PRIMARY KEY ("Id"),
    CONSTRAINT "EntityAnalysisModelGraphRecall_EntityAnalysisModelId_fkey" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelGraphRecall" IS 'An entity a model recalls from the graph at invocation: the payload field whose value names a graph node, read as a typed object under Graph.{Name} in rules (distances to confirmed cases and to tags, hub flag, degrees, community rate, centralities, pattern membership and, against a named counterpart entity, the edge facts). The HTTP Adaptation twin for the network graph.';
```

## EntityAnalysisModelGraphRecall indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelGraphRecall_Model" ON "EntityAnalysisModelGraphRecall" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE UNIQUE INDEX "IX_EntityAnalysisModelGraphRecall_Name" ON "EntityAnalysisModelGraphRecall" USING btree ("EntityAnalysisModelId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## EntityAnalysisModelGraphRecall relationships

The EntityAnalysisModelGraphRecall table joins to these tables:

```text
"EntityAnalysisModelGraphRecall"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
"EntityAnalysisModelGraphRecall"."ImportId" = "Import"."Id" (by name, many to zero or one, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModelGraphRecall table:

```text
"EntityAnalysisModelGraphRecallVersion"."EntityAnalysisModelGraphRecallId" = "EntityAnalysisModelGraphRecall"."Id" (by name, many to one, "EntityAnalysisModelGraphRecallVersion" not readable by dynamic SQL, "EntityAnalysisModelGraphRecall" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelGraphRecall table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelGraphRecall["EntityAnalysisModelGraphRecall (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelId FK
        int ImportId
    }
    EntityAnalysisModelGraphRecallVersion["EntityAnalysisModelGraphRecallVersion (not readable by dynamic SQL)"] {
        int EntityAnalysisModelGraphRecallId
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelGraphRecall }o--|| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelGraphRecall }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelGraphRecallVersion }o..|| EntityAnalysisModelGraphRecall : "EntityAnalysisModelGraphRecallId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelGraphRecall", "EntityAnalysisModelGraphRecallVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelGraphRecall code

The EntityAnalysisModelGraphRecall table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelGraphRecall` in `Jube.Data/Poco/EntityAnalysisModelGraphRecall.cs`.
