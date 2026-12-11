---
layout: default
title: CacheSanction
parent: Cache Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CacheSanction

Cached sanction match results keyed by the multipart string and the distance threshold they were matched at, so a repeated name does not pay for the Levenshtein search twice.

The CacheSanction table is in the Cache area of the database schema and has 6 columns.

Dynamic SQL may not read the CacheSanction table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CacheSanction columns

```sql
CREATE TABLE "CacheSanction" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" bigint,
    "MultiPartString" text,
    "DistanceThreshold" integer,
    "Value" double precision,
    "CreatedDate" timestamp without time zone,
    CONSTRAINT "PK_CacheSanction" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CacheSanction" IS 'Cached sanction match results keyed by the multipart string and the distance threshold they were matched at, so a repeated name does not pay for the Levenshtein search twice.';
```

## CacheSanction indexes

```sql
CREATE INDEX "IX_CacheSanction_EntityAnalysisModelId_MultiPartString_Distance" ON "CacheSanction" USING btree ("EntityAnalysisModelId", "MultiPartString", "DistanceThreshold", "CreatedDate" DESC) INCLUDE ("Value");
```

## CacheSanction relationships

The CacheSanction table joins to these tables:

```text
"CacheSanction"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to zero or one, "CacheSanction" not readable by dynamic SQL)
```

The diagram of the CacheSanction table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CacheSanction["CacheSanction (not readable by dynamic SQL)"] {
        bigint Id PK
        bigint EntityAnalysisModelId
    }
    EntityAnalysisModel {
        int Id PK
    }
    CacheSanction }o..o| EntityAnalysisModel : "EntityAnalysisModelId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CacheSanction". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CacheSanction code

The CacheSanction table is mapped by the class `Jube.Data.Poco.CacheSanction` in `Jube.Data/Poco/CacheSanction.cs`.
