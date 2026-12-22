---
layout: default
title: EntityAnalysisModelEngineSnapshot
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelEngineSnapshot

The whole of one model's synchronised configuration as the engine holds it, written per instance, which is how what a running engine actually believes can be compared with what the database says.

The EntityAnalysisModelEngineSnapshot table is in the Monitoring area of the database schema and has 9 columns.

Dynamic SQL may not read the EntityAnalysisModelEngineSnapshot table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityAnalysisModelEngineSnapshot columns

```sql
CREATE TABLE "EntityAnalysisModelEngineSnapshot" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Instance" text NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "EntityAnalysisModelId" integer NOT NULL,
    "Json" jsonb NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_EntityAnalysisModelEngineSnapshot" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelEngineSnapshot" IS 'The whole of one model''s synchronised configuration as the engine holds it, written per instance, which is how what a running engine actually believes can be compared with what the database says.';
```

## EntityAnalysisModelEngineSnapshot indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelEngineSnapshot_CreatedDate" ON "EntityAnalysisModelEngineSnapshot" USING btree ("CreatedDate");
CREATE UNIQUE INDEX "IX_EntityAnalysisModelEngineSnapshot_Instance_EntityAnalysisMod" ON "EntityAnalysisModelEngineSnapshot" USING btree ("Instance", "EntityAnalysisModelId");
CREATE INDEX "IX_EntityAnalysisModelEngineSnapshot_TenantRegistryId_EntityAna" ON "EntityAnalysisModelEngineSnapshot" USING btree ("TenantRegistryId", "EntityAnalysisModelId");
```

## EntityAnalysisModelEngineSnapshot relationships

The EntityAnalysisModelEngineSnapshot table joins to these tables:

```text
"EntityAnalysisModelEngineSnapshot"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL)
"EntityAnalysisModelEngineSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityAnalysisModelEngineSnapshot" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityAnalysisModelEngineSnapshot table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelEngineSnapshot["EntityAnalysisModelEngineSnapshot (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int EntityAnalysisModelId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityAnalysisModelEngineSnapshot }o..|| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
    EntityAnalysisModelEngineSnapshot }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityAnalysisModelEngineSnapshot", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityAnalysisModelEngineSnapshot code

The EntityAnalysisModelEngineSnapshot table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelEngineSnapshot` in `Jube.Data/Poco/EntityAnalysisModelEngineSnapshot.cs`.
