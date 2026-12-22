---
layout: default
title: EntityAnalysisModelDictionaryCsvFileUpload
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelDictionaryCsvFileUpload

One upload of a CSV file into a dictionary, recording how many records and errors it produced.

The EntityAnalysisModelDictionaryCsvFileUpload table is in the Models area of the database schema and has 13 columns.

Dynamic SQL may read the EntityAnalysisModelDictionaryCsvFileUpload table.

## EntityAnalysisModelDictionaryCsvFileUpload columns

```sql
CREATE TABLE "EntityAnalysisModelDictionaryCsvFileUpload" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelDictionaryId" integer,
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
    CONSTRAINT "PK_EntityAnalysisModelDictionaryCsvFileUpload" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionaryCsvFileUpload_EntityAnalysisMod" FOREIGN KEY ("EntityAnalysisModelDictionaryId") REFERENCES "EntityAnalysisModelDictionary" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelDictionaryCsvFileUpload" IS 'One upload of a CSV file into a dictionary, recording how many records and errors it produced.';
```

## EntityAnalysisModelDictionaryCsvFileUpload indexes

The EntityAnalysisModelDictionaryCsvFileUpload table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelDictionaryCsvFileUpload relationships

The EntityAnalysisModelDictionaryCsvFileUpload table joins to these tables:

```text
"EntityAnalysisModelDictionaryCsvFileUpload"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelDictionaryCsvFileUpload table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelDictionary {
        int Id PK
    }
    EntityAnalysisModelDictionaryCsvFileUpload {
        int Id PK
        int EntityAnalysisModelDictionaryId FK
    }
    EntityAnalysisModelDictionaryCsvFileUpload }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelDictionaryCsvFileUpload code

The EntityAnalysisModelDictionaryCsvFileUpload table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelDictionaryCsvFileUpload` in `Jube.Data/Poco/EntityAnalysisModelDictionaryCsvFileUpload.cs`.
