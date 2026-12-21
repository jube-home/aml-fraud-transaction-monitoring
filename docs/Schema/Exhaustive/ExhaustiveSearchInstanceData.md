---
layout: default
title: ExhaustiveSearchInstanceData
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceData

The prepared training matrix for an Exhaustive model: the dependent value, the anomaly score and the independent values for one row, after filtering, normalisation and sampling.

The ExhaustiveSearchInstanceData table is in the Exhaustive area of the database schema and has 9 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceData table.

## ExhaustiveSearchInstanceData columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceData" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceId" integer,
    "Dependent" real,
    "Anomaly" real,
    "Independent" double precision[],
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceData" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceData_ExhaustiveSearchInstanceId_Exha" FOREIGN KEY ("ExhaustiveSearchInstanceId") REFERENCES "ExhaustiveSearchInstance" ("Id"),
    CONSTRAINT "FK_ExhaustiveSearchInstanceData_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceData" IS 'The prepared training matrix for an Exhaustive model: the dependent value, the anomaly score and the independent values for one row, after filtering, normalisation and sampling.';
```

## ExhaustiveSearchInstanceData indexes

```sql
CREATE INDEX "IX_ExhaustiveSearchInstanceData_ExhaustiveSearchInstanceId" ON "ExhaustiveSearchInstanceData" USING btree ("ExhaustiveSearchInstanceId");
CREATE INDEX "IX_ExhaustiveSearchInstanceData_ImportId" ON "ExhaustiveSearchInstanceData" USING btree ("ImportId");
```

## ExhaustiveSearchInstanceData relationships

The ExhaustiveSearchInstanceData table joins to these tables:

```text
"ExhaustiveSearchInstanceData"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceData"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceData table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceData {
        int Id PK
        int ExhaustiveSearchInstanceId FK
        int ImportId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceData }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceData }o--o| Import : "ImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceData code

The ExhaustiveSearchInstanceData table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceData` in `Jube.Data/Poco/ExhaustiveSearchInstanceData.cs`.
