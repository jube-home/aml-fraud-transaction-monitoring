---
layout: default
title: EntityAnalysisModelHoldDecision
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelHoldDecision

A request to release or refuse a held payment outside a case. It moves nothing on its own: it is approved in EntityApproval and the approval calls the release hook of the model. Whether it was applied is read from the Hold block of the archived transaction, whose decision carries the id of the request.

The EntityAnalysisModelHoldDecision table is in the Models area of the database schema and has 17 columns.

Dynamic SQL may not read the EntityAnalysisModelHoldDecision table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelHoldDecision columns

```sql
CREATE TABLE "EntityAnalysisModelHoldDecision" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    CONSTRAINT "PK_EntityAnalysisModelHoldDecision" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelHoldDecision_EntityAnalysisModelId" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelHoldDecision" IS 'A request to release or refuse a held payment outside a case. It moves nothing on its own: it is approved in EntityApproval and the approval calls the release hook of the model. Whether it was applied is read from the Hold block of the archived transaction, whose decision carries the id of the request.';
```

## EntityAnalysisModelHoldDecision indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelHoldDecision_ModelId_Deleted" ON "EntityAnalysisModelHoldDecision" USING btree ("EntityAnalysisModelId", "Deleted");
CREATE UNIQUE INDEX "UX_EntityAnalysisModelHoldDecision_Open" ON "EntityAnalysisModelHoldDecision" USING btree ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0;
```

## EntityAnalysisModelHoldDecision relationships

The EntityAnalysisModelHoldDecision table joins to these tables:

```text
"EntityAnalysisModelHoldDecision"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
```

These tables join to the EntityAnalysisModelHoldDecision table:

```text
"EntityAnalysisModelHoldDecisionVersion"."EntityAnalysisModelHoldDecisionId" = "EntityAnalysisModelHoldDecision"."Id" (by name, many to zero or one, "EntityAnalysisModelHoldDecisionVersion" not readable by dynamic SQL, "EntityAnalysisModelHoldDecision" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelHoldDecision table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelHoldDecision["EntityAnalysisModelHoldDecision (not readable by dynamic SQL)"] {
        int Id PK
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModelHoldDecisionVersion["EntityAnalysisModelHoldDecisionVersion (not readable by dynamic SQL)"] {
        int EntityAnalysisModelHoldDecisionId
    }
    EntityAnalysisModelHoldDecision }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared, not readable by dynamic SQL"
    EntityAnalysisModelHoldDecisionVersion }o..o| EntityAnalysisModelHoldDecision : "EntityAnalysisModelHoldDecisionId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelHoldDecision", "EntityAnalysisModelHoldDecisionVersion". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelHoldDecision code

The EntityAnalysisModelHoldDecision table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelHoldDecision` in `Jube.Data/Poco/EntityAnalysisModelHoldDecision.cs`.
