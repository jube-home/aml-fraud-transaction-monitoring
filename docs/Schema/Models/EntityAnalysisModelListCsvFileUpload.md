---
layout: default
title: EntityAnalysisModelListCsvFileUpload
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelListCsvFileUpload

One upload of a CSV file into a list, recording how many records and errors it produced.

The EntityAnalysisModelListCsvFileUpload table is in the Models area of the database schema and has 13 columns.

Dynamic SQL may read the EntityAnalysisModelListCsvFileUpload table.

## EntityAnalysisModelListCsvFileUpload columns

```sql
CREATE TABLE "EntityAnalysisModelListCsvFileUpload" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelListId" integer,
    "FileName" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Records" integer,
    "Errors" integer,
    "Length" bigint,
    "Version" integer,
    "InheritedId" integer,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelListCsvFileUpload" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelListCsvFileUpload_EntityAnalysisModelList" FOREIGN KEY ("EntityAnalysisModelListId") REFERENCES "EntityAnalysisModelList" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelListCsvFileUpload" IS 'One upload of a CSV file into a list, recording how many records and errors it produced.';
```

## EntityAnalysisModelListCsvFileUpload indexes

The EntityAnalysisModelListCsvFileUpload table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelListCsvFileUpload relationships

The EntityAnalysisModelListCsvFileUpload table joins to these tables:

```text
"EntityAnalysisModelListCsvFileUpload"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelListCsvFileUpload table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelList {
        int Id PK
    }
    EntityAnalysisModelListCsvFileUpload {
        int Id PK
        int EntityAnalysisModelListId FK
    }
    EntityAnalysisModelListCsvFileUpload }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelListCsvFileUpload code

The EntityAnalysisModelListCsvFileUpload table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelListCsvFileUpload` in `Jube.Data/Poco/EntityAnalysisModelListCsvFileUpload.cs`.
