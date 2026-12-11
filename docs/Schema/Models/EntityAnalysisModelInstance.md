---
layout: default
title: EntityAnalysisModelInstance
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelInstance

The pairing of one model with one running engine instance, which is what lets per model, per instance counters be attributed.

The EntityAnalysisModelInstance table is in the Models area of the database schema and has 5 columns.

Dynamic SQL may read the EntityAnalysisModelInstance table.

## EntityAnalysisModelInstance columns

```sql
CREATE TABLE "EntityAnalysisModelInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "EntityAnalysisModelId" integer,
    "EntityAnalysisInstanceGuid" uuid,
    "EntityAnalysisModelInstanceGuid" uuid,
    CONSTRAINT "PK_EntityAnalysisModelInstance" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelInstance_EntityAnalysisInstanceGuid_Entit" FOREIGN KEY ("EntityAnalysisInstanceGuid") REFERENCES "EntityAnalysisInstance" ("Guid"),
    CONSTRAINT "FK_EntityAnalysisModelInstance_EntityAnalysisModelId_EntityAnal" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelInstance" IS 'The pairing of one model with one running engine instance, which is what lets per model, per instance counters be attributed.';
```

## EntityAnalysisModelInstance indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelInstance_EntityAnalysisInstanceGuid" ON "EntityAnalysisModelInstance" USING btree ("EntityAnalysisInstanceGuid");
CREATE INDEX "IX_EntityAnalysisModelInstance_EntityAnalysisModelId" ON "EntityAnalysisModelInstance" USING btree ("EntityAnalysisModelId");
CREATE INDEX "IX_EntityAnalysisModelInstance_EntityAnalysisModelInstanceGuid" ON "EntityAnalysisModelInstance" USING btree ("EntityAnalysisModelInstanceGuid");
```

## EntityAnalysisModelInstance relationships

The EntityAnalysisModelInstance table joins to these tables:

```text
"EntityAnalysisModelInstance"."EntityAnalysisInstanceGuid" = "EntityAnalysisInstance"."Guid" (declared, many to zero or one, "EntityAnalysisInstance" not readable by dynamic SQL)
"EntityAnalysisModelInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelInstance table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisInstance["EntityAnalysisInstance (not readable by dynamic SQL)"] {
        uuid Guid UK
    }
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelInstance {
        int Id PK
        int EntityAnalysisModelId FK
        uuid EntityAnalysisInstanceGuid FK
    }
    EntityAnalysisModelInstance }o--o| EntityAnalysisInstance : "EntityAnalysisInstanceGuid = Guid, declared, not readable by dynamic SQL"
    EntityAnalysisModelInstance }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisInstance". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelInstance code

The EntityAnalysisModelInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelInstance` in `Jube.Data/Poco/EntityAnalysisModelInstance.cs`.
