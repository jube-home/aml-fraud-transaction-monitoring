---
layout: default
title: CaseCreationWarning
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseCreationWarning

One row per case creation stage that ran slower than its warning threshold, naming the workflow and the case key. Written only on breach.

The CaseCreationWarning table is in the Cases area of the database schema and has 12 columns.

Dynamic SQL may read the CaseCreationWarning table.

## CaseCreationWarning columns

```sql
CREATE TABLE "CaseCreationWarning" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "OccurredDate" timestamp without time zone,
    "TenantRegistryId" integer,
    "EntityAnalysisModelInstanceEntryGuid" uuid,
    "CaseWorkflowGuid" uuid,
    "CaseKey" character varying(255),
    "CaseKeyValue" character varying(255),
    "StageId" integer,
    -- Stage of case creation the counter or warning belongs to. 1=Existing case priority lookup, 2=Workflow status lookup and persist, 3=Notification, 4=HTTP endpoint.
    "Destination" character varying(255),
    "DurationMicroseconds" bigint,
    "CreatedDate" timestamp without time zone,
    "Instance" character varying(255),
    CONSTRAINT "PK_CaseCreationWarning" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseCreationWarning" IS 'One row per case creation stage that ran slower than its warning threshold, naming the workflow and the case key. Written only on breach.';
```

## CaseCreationWarning indexes

```sql
CREATE INDEX "IX_CaseCreationWarning_CaseKeyValue_Trgm" ON "CaseCreationWarning" USING gin ((lower("CaseKeyValue")) gin_trgm_ops);
CREATE INDEX "IX_CaseCreationWarning_CreatedDate" ON "CaseCreationWarning" USING btree ("CreatedDate");
CREATE INDEX "IX_CaseCreationWarning_OccurredDate" ON "CaseCreationWarning" USING btree ("OccurredDate");
CREATE INDEX "IX_CaseCreationWarning_StageId" ON "CaseCreationWarning" USING btree ("StageId");
CREATE INDEX "IX_CaseCreationWarning_TenantRegistryId" ON "CaseCreationWarning" USING btree ("TenantRegistryId");
```

## CaseCreationWarning relationships

The CaseCreationWarning table joins to these tables:

```text
"CaseCreationWarning"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseCreationWarning table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseCreationWarning {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseCreationWarning }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseCreationWarning code

The CaseCreationWarning table is mapped by the class `Jube.Data.Poco.CaseCreationWarning` in `Jube.Data/Poco/CaseCreationWarning.cs`.
