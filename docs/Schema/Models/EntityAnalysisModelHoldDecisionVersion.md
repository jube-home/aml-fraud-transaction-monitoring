---
layout: default
title: EntityAnalysisModelHoldDecisionVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelHoldDecisionVersion

The earlier state of an EntityAnalysisModelHoldDecision recorded each time it is resubmitted or retracted; the live row is in EntityAnalysisModelHoldDecision.

The EntityAnalysisModelHoldDecisionVersion table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may not read the EntityAnalysisModelHoldDecisionVersion table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelHoldDecisionVersion columns

```sql
CREATE TABLE "EntityAnalysisModelHoldDecisionVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelHoldDecisionId" integer,
    -- The row this earlier state belongs to, matching EntityAnalysisModelHoldDecision.Id.
    "Guid" uuid,
    "EntityAnalysisModelId" integer,
    -- The model of the held transaction, matching EntityAnalysisModel.Id.
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    -- The held transaction the request is about, matching Archive.EntityAnalysisModelInstanceEntryGuid.
    "EntryKeyValue" text,
    -- The entry key value of the held transaction when the request was made.
    "ActionId" smallint,
    -- What is asked for: 1 Release, 2 Refuse.
    "Reason" character varying(1000),
    -- Why the maker asks for the payment to be released or refused; recorded with the decision when it is applied.
    "RangeName" text,
    -- Name of the response elevation range that held the transaction, as it stood when the request was made.
    "Elevation" integer,
    -- The response elevation of the transaction when the request was made.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    -- The maker of the request.
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- 1 once the request is retracted.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    -- The version approvals are recorded against; a resubmission raises it.
    CONSTRAINT "PK_EntityAnalysisModelHoldDecisionVersion" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelHoldDecisionVersion" IS 'The earlier state of an EntityAnalysisModelHoldDecision recorded each time it is resubmitted or retracted; the live row is in EntityAnalysisModelHoldDecision.';
```

## EntityAnalysisModelHoldDecisionVersion indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelHoldDecisionVersion_ParentId" ON "EntityAnalysisModelHoldDecisionVersion" USING btree ("EntityAnalysisModelHoldDecisionId");
```

## EntityAnalysisModelHoldDecisionVersion relationships

The EntityAnalysisModelHoldDecisionVersion table joins to these tables:

```text
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL)
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelHoldDecisionId" = "EntityAnalysisModelHoldDecision"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelHoldDecisionVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelHoldDecision["EntityAnalysisModelHoldDecision (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelHoldDecisionVersion["EntityAnalysisModelHoldDecisionVersion (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelHoldDecisionId
        int EntityAnalysisModelId
    }
    EntityAnalysisModelHoldDecisionVersion }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelHoldDecisionVersion }o..o| EntityAnalysisModelHoldDecision : "EntityAnalysisModelHoldDecisionId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelHoldDecision", "EntityAnalysisModelHoldDecisionVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelHoldDecisionVersion code

The EntityAnalysisModelHoldDecisionVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelHoldDecisionVersion` in `Jube.Data/Poco/EntityAnalysisModelHoldDecisionVersion.cs`.
