---
layout: default
title: ExhaustiveSearchInstanceCategoricalField
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveSearchInstanceCategoricalField

A categorical payload field one hot encoded for an Exhaustive model, with the vocabulary of levels it was fitted against. Each resulting indicator becomes its own ExhaustiveSearchInstanceVariable.

The ExhaustiveSearchInstanceCategoricalField table is in the Exhaustive area of the database schema and has 9 columns.

Dynamic SQL may read the ExhaustiveSearchInstanceCategoricalField table.

## ExhaustiveSearchInstanceCategoricalField columns

```sql
CREATE TABLE "ExhaustiveSearchInstanceCategoricalField" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveSearchInstanceId" integer,
    "SourceName" character varying(512),
    "ProcessingTypeId" smallint,
    -- Which part of the invocation payload the value is read from at recall, and the prefix the variable is named with. 1=Payload, 2=Dictionary, 3=TtlCounter, 4=Sanction, 5=Abstraction, 6=AbstractionCalculation. Anything else, NULL included, is read as Abstraction. Categorical fields are always 1, since only payload fields are one hot encoded. This is NOT the same enumeration as ArchiveKey.ProcessingTypeId, which numbers the same concepts differently.
    "VocabularyJson" text,
    "CreatedDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "ImportId" integer,
    CONSTRAINT "PK_ExhaustiveSearchInstanceCategoricalField" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ESICategoricalField_Instance" FOREIGN KEY ("ExhaustiveSearchInstanceId") REFERENCES "ExhaustiveSearchInstance" ("Id")
);
COMMENT ON TABLE "ExhaustiveSearchInstanceCategoricalField" IS 'A categorical payload field one hot encoded for an Exhaustive model, with the vocabulary of levels it was fitted against. Each resulting indicator becomes its own ExhaustiveSearchInstanceVariable.';
```

## ExhaustiveSearchInstanceCategoricalField indexes

```sql
CREATE INDEX "IX_ESICategoricalField_InstanceId" ON "ExhaustiveSearchInstanceCategoricalField" USING btree ("ExhaustiveSearchInstanceId");
```

## ExhaustiveSearchInstanceCategoricalField relationships

The ExhaustiveSearchInstanceCategoricalField table joins to these tables:

```text
"ExhaustiveSearchInstanceCategoricalField"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceCategoricalField"."ImportId" = "Import"."Id" (by name, many to zero or one)
```

These tables join to the ExhaustiveSearchInstanceCategoricalField table:

```text
"ExhaustiveSearchInstanceVariable"."CategoricalFieldId" = "ExhaustiveSearchInstanceCategoricalField"."Id" (declared, many to zero or one)
```

The diagram of the ExhaustiveSearchInstanceCategoricalField table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveSearchInstance {
        int Id PK
    }
    ExhaustiveSearchInstanceCategoricalField {
        int Id PK
        int ExhaustiveSearchInstanceId FK
        int ImportId
    }
    ExhaustiveSearchInstanceVariable {
        int CategoricalFieldId FK
    }
    Import {
        int Id PK
    }
    ExhaustiveSearchInstanceCategoricalField }o--o| ExhaustiveSearchInstance : "ExhaustiveSearchInstanceId = Id, declared"
    ExhaustiveSearchInstanceCategoricalField }o..o| Import : "ImportId = Id, by name"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstanceCategoricalField : "CategoricalFieldId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ExhaustiveSearchInstanceCategoricalField code

The ExhaustiveSearchInstanceCategoricalField table is mapped by the class `Jube.Data.Poco.ExhaustiveSearchInstanceCategoricalField` in `Jube.Data/Poco/ExhaustiveSearchInstanceCategoricalField.cs`.
