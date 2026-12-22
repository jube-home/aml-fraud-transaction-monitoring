---
layout: default
title: EntityAnalysisModelSynchronisationSchedule
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSynchronisationSchedule

A request for the engines of a tenant to resynchronise their configuration at a given time.

The EntityAnalysisModelSynchronisationSchedule table is in the Monitoring area of the database schema and has 6 columns.

Dynamic SQL may read the EntityAnalysisModelSynchronisationSchedule table.

## EntityAnalysisModelSynchronisationSchedule columns

```sql
CREATE TABLE "EntityAnalysisModelSynchronisationSchedule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "ScheduleDate" timestamp without time zone,
    "TenantRegistryId" integer,
    "CreatedUser" text NOT NULL,
    "EntityAnalysisModelId" integer,
    -- The single model this schedule row asks the engine to synchronise. Null means every model in the tenant, which is what every row meant before this column existed. A row for one model leaves the other models of the tenant loaded as they are; the row is removed with the model.
    CONSTRAINT "PK_EntityAnalysisModelSynchronisationSchedule" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelSynchronisationSchedule_EntityAnalysisMod" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_EntityAnalysisModelSynchronisationSchedule_TenantRegistryId_" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSynchronisationSchedule" IS 'A request for the engines of a tenant to resynchronise their configuration at a given time.';
```

## EntityAnalysisModelSynchronisationSchedule indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSynchronisationSchedule_ModelId" ON "EntityAnalysisModelSynchronisationSchedule" USING btree ("EntityAnalysisModelId");
```

## EntityAnalysisModelSynchronisationSchedule relationships

The EntityAnalysisModelSynchronisationSchedule table joins to these tables:

```text
"EntityAnalysisModelSynchronisationSchedule"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"EntityAnalysisModelSynchronisationSchedule"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelSynchronisationSchedule table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSynchronisationSchedule {
        int Id PK
        int TenantRegistryId FK
        int EntityAnalysisModelId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelSynchronisationSchedule }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
    EntityAnalysisModelSynchronisationSchedule }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelSynchronisationSchedule code

The EntityAnalysisModelSynchronisationSchedule table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSynchronisationSchedule` in `Jube.Data/Poco/EntityAnalysisModelSynchronisationSchedule.cs`.
