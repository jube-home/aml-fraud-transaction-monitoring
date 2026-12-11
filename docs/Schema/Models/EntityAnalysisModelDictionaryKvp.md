---
layout: default
title: EntityAnalysisModelDictionaryKvp
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelDictionaryKvp

One key and value pair in a dictionary, optionally expiring at DeleteExpiryDate.

The EntityAnalysisModelDictionaryKvp table is in the Models area of the database schema and has 18 columns.

Dynamic SQL may read the EntityAnalysisModelDictionaryKvp table.

## EntityAnalysisModelDictionaryKvp columns

```sql
CREATE TABLE "EntityAnalysisModelDictionaryKvp" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelDictionaryId" integer,
    "KvpKey" text,
    "KvpValue" double precision,
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Version" integer,
    "InheritedId" integer,
    "Guid" uuid,
    "ImportId" integer,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "DeleteExpiryDate" timestamp without time zone,
    CONSTRAINT "PK_EntityAnalysisModelDictionaryKvp" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictiona" FOREIGN KEY ("EntityAnalysisModelDictionaryId") REFERENCES "EntityAnalysisModelDictionary" ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelDictionaryKvp_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelDictionaryKvp" IS 'One key and value pair in a dictionary, optionally expiring at DeleteExpiryDate.';
```

## EntityAnalysisModelDictionaryKvp indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictiona" ON "EntityAnalysisModelDictionaryKvp" USING btree ("EntityAnalysisModelDictionaryId", "Deleted");
CREATE INDEX "IX_EntityAnalysisModelDictionaryKvp_Guid" ON "EntityAnalysisModelDictionaryKvp" USING btree ("Guid");
CREATE INDEX "IX_EntityAnalysisModelDictionaryKvp_ImportId" ON "EntityAnalysisModelDictionaryKvp" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_EntityAnalysisModelDictionaryKvp_Live" ON "EntityAnalysisModelDictionaryKvp" USING btree ("EntityAnalysisModelDictionaryId", "KvpKey") WHERE COALESCE("Deleted", 0) = 0;
```

## EntityAnalysisModelDictionaryKvp relationships

The EntityAnalysisModelDictionaryKvp table joins to these tables:

```text
"EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId" = "EntityAnalysisModelDictionary"."Id" (declared, many to zero or one)
"EntityAnalysisModelDictionaryKvp"."ImportId" = "Import"."Id" (declared, many to zero or one)
```

These tables join to the EntityAnalysisModelDictionaryKvp table:

```text
"EntityAnalysisModelDictionaryKvpVersion"."EntityAnalysisModelDictionaryKvpId" = "EntityAnalysisModelDictionaryKvp"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelDictionaryKvp table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModelDictionary {
        int Id PK
    }
    EntityAnalysisModelDictionaryKvp {
        int Id PK
        int EntityAnalysisModelDictionaryId FK
        int ImportId FK
    }
    EntityAnalysisModelDictionaryKvpVersion {
        int EntityAnalysisModelDictionaryKvpId FK
    }
    Import {
        int Id PK
    }
    EntityAnalysisModelDictionaryKvp }o--o| EntityAnalysisModelDictionary : "EntityAnalysisModelDictionaryId = Id, declared"
    EntityAnalysisModelDictionaryKvp }o--o| Import : "ImportId = Id, declared"
    EntityAnalysisModelDictionaryKvpVersion }o--o| EntityAnalysisModelDictionaryKvp : "EntityAnalysisModelDictionaryKvpId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelDictionaryKvp code

The EntityAnalysisModelDictionaryKvp table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelDictionaryKvp` in `Jube.Data/Poco/EntityAnalysisModelDictionaryKvp.cs`.
