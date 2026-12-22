---
layout: default
title: EntityAnalysisInstance
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisInstance

One engine process that has started, identified by a Guid and the instance name it runs under. Everything named Instance elsewhere in the observability tables refers back to this.

The EntityAnalysisInstance table is in the Monitoring area of the database schema and has 4 columns.

Dynamic SQL may not read the EntityAnalysisInstance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisInstance columns

```sql
CREATE TABLE "EntityAnalysisInstance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Guid" uuid,
    "Instance" text,
    CONSTRAINT "PK_EntityAnalysisInstance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisInstance" IS 'One engine process that has started, identified by a Guid and the instance name it runs under. Everything named Instance elsewhere in the observability tables refers back to this.';
```

## EntityAnalysisInstance indexes

```sql
CREATE UNIQUE INDEX "IX_EntityAnalysisInstance_Guid" ON "EntityAnalysisInstance" USING btree ("Guid");
```

## EntityAnalysisInstance relationships

These tables join to the EntityAnalysisInstance table:

```text
"EntityAnalysisModelInstance"."EntityAnalysisInstanceGuid" = "EntityAnalysisInstance"."Guid" (declared, many to zero or one, "EntityAnalysisInstance" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisInstance table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisInstance["EntityAnalysisInstance (not readable by dynamic SQL)"] {
        int Id PK
        uuid Guid UK
    }
    EntityAnalysisModelInstance {
        uuid EntityAnalysisInstanceGuid FK
    }
    EntityAnalysisModelInstance }o--o| EntityAnalysisInstance : "EntityAnalysisInstanceGuid = Guid, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisInstance". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisInstance code

The EntityAnalysisInstance table is mapped by the class `Jube.Data.Poco.EntityAnalysisInstance` in `Jube.Data/Poco/EntityAnalysisInstance.cs`.
