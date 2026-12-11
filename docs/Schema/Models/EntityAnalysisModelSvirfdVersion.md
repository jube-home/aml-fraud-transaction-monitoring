---
layout: default
title: EntityAnalysisModelSvirfdVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSvirfdVersion

Version history of EntityAnalysisModelSvirfd, one row per saved change.

The EntityAnalysisModelSvirfdVersion table is in the Models area of the database schema and has 20 columns.

Dynamic SQL may not read the EntityAnalysisModelSvirfdVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelSvirfdVersion columns

```sql
CREATE TABLE "EntityAnalysisModelSvirfdVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelSvirfdId" integer NOT NULL,
    -- The row this earlier state belongs to, matching EntityAnalysisModelSvirfd.Id.
    "EntityAnalysisModelId" integer NOT NULL,
    -- The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.
    "Name" text NOT NULL,
    -- The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.
    "RequestXPathName" text NOT NULL,
    -- The model request XPath of data type IP (8) whose value is the address looked up.
    "ResponsePayload" smallint DEFAULT (0) NOT NULL,
    -- When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.
    "ReportTable" smallint DEFAULT (1) NOT NULL,
    -- When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.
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
    "Narrative" smallint DEFAULT (1) NOT NULL,
    -- When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.
    "Description" character varying(500),
    -- The Description the Svirfd carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelSvirfd.
    CONSTRAINT "EntityAnalysisModelSvirfdVersion_pkey" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSvirfdVersion" IS 'Version history of EntityAnalysisModelSvirfd, one row per saved change.';
```

## EntityAnalysisModelSvirfdVersion indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSvirfdVersion_Parent" ON "EntityAnalysisModelSvirfdVersion" USING btree ("EntityAnalysisModelSvirfdId");
```

## EntityAnalysisModelSvirfdVersion relationships

The EntityAnalysisModelSvirfdVersion table joins to these tables:

```text
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL)
"EntityAnalysisModelSvirfdVersion"."EntityAnalysisModelSvirfdId" = "EntityAnalysisModelSvirfd"."Id" (by name, many to one, "EntityAnalysisModelSvirfdVersion" not readable by dynamic SQL, "EntityAnalysisModelSvirfd" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelSvirfdVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSvirfd["EntityAnalysisModelSvirfd (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelSvirfdVersion["EntityAnalysisModelSvirfdVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelSvirfdId
        int EntityAnalysisModelId
    }
    EntityAnalysisModelSvirfdVersion }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelSvirfdVersion }o..|| EntityAnalysisModelSvirfd : "EntityAnalysisModelSvirfdId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelSvirfd", "EntityAnalysisModelSvirfdVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelSvirfdVersion code

The EntityAnalysisModelSvirfdVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSvirfdVersion` in `Jube.Data/Poco/EntityAnalysisModelSvirfdVersion.cs`.
