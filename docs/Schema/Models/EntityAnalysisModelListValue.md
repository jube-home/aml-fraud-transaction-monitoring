---
layout: default
title: EntityAnalysisModelListValue
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelListValue

One value in a list, optionally expiring at DeleteExpiryDate.

The EntityAnalysisModelListValue table is in the Models area of the database schema and has 15 columns.

Dynamic SQL may read the EntityAnalysisModelListValue table.

## EntityAnalysisModelListValue columns

```sql
CREATE TABLE "EntityAnalysisModelListValue" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelListId" integer,
    "ListValue" text,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "InheritedId" integer,
    "Version" integer,
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeleteExpiryDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelListValue" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelListValue_EntityAnalysisModelListId_Entit" FOREIGN KEY ("EntityAnalysisModelListId") REFERENCES "EntityAnalysisModelList" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelListValue_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelListValue" IS 'One value in a list, optionally expiring at DeleteExpiryDate.';
```

## EntityAnalysisModelListValue indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelListValue_EntityAnalysisModelListId_Delet" ON "EntityAnalysisModelListValue" USING btree ("EntityAnalysisModelListId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelListValue_Guid" ON "EntityAnalysisModelListValue" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelListValue_ImportId" ON "EntityAnalysisModelListValue" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_EntityAnalysisModelListValue_Live" ON "EntityAnalysisModelListValue" USING btree ("EntityAnalysisModelListId", "ListValue") WHERE COALESCE("Deleted", 0) = 0;
```

## EntityAnalysisModelListValue relationships

The EntityAnalysisModelListValue table joins to these tables:

```text
"EntityAnalysisModelListValue"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (declared, many to zero or one)
"EntityAnalysisModelListValue"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelListValue table:

```text
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListValueId" = "EntityAnalysisModelListValue"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelListValue table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelList {
        int Id PK
    }
    EntityAnalysisModelListValue {
        int Id PK
        int EntityAnalysisModelListId FK
        int ImportId FK
    }
    EntityAnalysisModelListValueVersion {
        int EntityAnalysisModelListValueId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelListValue }o--o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, declared"
    EntityAnalysisModelListValue }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelListValueVersion }o--o| EntityAnalysisModelListValue : "EntityAnalysisModelListValueId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelListValue code

The EntityAnalysisModelListValue table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelListValue` in `Jube.Data/Poco/EntityAnalysisModelListValue.cs`.
