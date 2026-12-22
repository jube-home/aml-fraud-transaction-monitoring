---
layout: default
title: EntityAnalysisModelListValueVersion
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelListValueVersion

Audit history for EntityAnalysisModelListValue. On update the superseded EntityAnalysisModelListValue row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelListValueId points back at the live row. See EntityAnalysisModelListValue for what the columns mean.

The EntityAnalysisModelListValueVersion table is in the Models area of the database schema and has 15 columns.

Dynamic SQL may read the EntityAnalysisModelListValueVersion table.

## EntityAnalysisModelListValueVersion columns

```sql
CREATE TABLE "EntityAnalysisModelListValueVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelListValueId" integer,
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
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeleteExpiryDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelListValueVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelListValueVersion_EntityAnalysisModelListV" FOREIGN KEY ("EntityAnalysisModelListValueId") REFERENCES "EntityAnalysisModelListValue" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelListValueVersion" IS 'Audit history for EntityAnalysisModelListValue. On update the superseded EntityAnalysisModelListValue row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelListValueId points back at the live row. See EntityAnalysisModelListValue for what the columns mean.';
```

## EntityAnalysisModelListValueVersion indexes

The EntityAnalysisModelListValueVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## EntityAnalysisModelListValueVersion relationships

The EntityAnalysisModelListValueVersion table joins to these tables:

```text
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListId" = "EntityAnalysisModelList"."Id" (by name, many to zero or one)
"EntityAnalysisModelListValueVersion"."EntityAnalysisModelListValueId" = "EntityAnalysisModelListValue"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelListValueVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelList {
        int Id PK
    }
    EntityAnalysisModelListValue {
        int Id PK
    }
    EntityAnalysisModelListValueVersion {
        int Id PK
        int EntityAnalysisModelListValueId FK
        int EntityAnalysisModelListId
    }
    EntityAnalysisModelListValueVersion }o..o| EntityAnalysisModelList : "EntityAnalysisModelListId = Id, by name"
    EntityAnalysisModelListValueVersion }o--o| EntityAnalysisModelListValue : "EntityAnalysisModelListValueId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelListValueVersion code

The EntityAnalysisModelListValueVersion table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelListValueVersion` in `Jube.Data/Poco/EntityAnalysisModelListValueVersion.cs`.
