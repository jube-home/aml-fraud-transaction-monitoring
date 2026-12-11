---
layout: default
title: CacheReferenceDate
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheReferenceDate

The CacheReferenceDate table has no description on its mapped class.

The CacheReferenceDate table is in the Cache area of the database schema and has 4 columns.

Dynamic SQL may not read the CacheReferenceDate table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheReferenceDate columns

```sql
CREATE TABLE "CacheReferenceDate" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "ReferenceDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    CONSTRAINT "PK_CacheReferenceDate" PRIMARY KEY ("Id")
);
```

## CacheReferenceDate indexes

```sql
CREATE UNIQUE INDEX "IX_CacheReferenceDate_EntityAnalysisModelId_EntityAnalysisModel" ON "CacheReferenceDate" USING btree ("EntityAnalysisModelId", "EntityAnalysisModelId") INCLUDE ("ReferenceDate");
```

## CacheReferenceDate relationships

The CacheReferenceDate table joins to these tables:

```text
"CacheReferenceDate"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheReferenceDate" not readable by dynamic SQL)
```

The diagram of the CacheReferenceDate table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheReferenceDate["CacheReferenceDate (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    CacheReferenceDate }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheReferenceDate". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheReferenceDate code

The CacheReferenceDate table is mapped by the class `Jube.Data.Poco.CacheReferenceDate` in `Jube.Data/Poco/CacheReferenceDate.cs`.
