---
layout: default
title: CaseFile
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseFile

Files attached to a case, with the bytes in Object.

The CaseFile table is in the Cases area of the database schema and has 17 columns.

Dynamic SQL may read the CaseFile table.

## CaseFile columns

```sql
CREATE TABLE "CaseFile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CaseId" integer NOT NULL,
    "CaseKey" text,
    "CaseKeyValue" text,
    "Name" text,
    "ContentType" text,
    "Extension" text,
    "Size" bigint,
    "Object" bytea,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "CaseNoteId" integer,
    -- The CaseNote the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.
    "CaseResearchId" integer,
    -- The CaseResearch the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.
    "Hash" text,
    -- Lower-case hex SHA-256 of Object, set on upload from the graph capture change onwards; null for older files.
    CONSTRAINT "PK_CaseFile" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CaseFile_CaseId_Case_Id" FOREIGN KEY ("CaseId") REFERENCES "Case" ("Id"),
    CONSTRAINT "FK_CaseFile_CaseNoteId_CaseNote_Id" FOREIGN KEY ("CaseNoteId") REFERENCES "CaseNote" ("Id"),
    CONSTRAINT "FK_CaseFile_CaseResearchId_CaseResearch_Id" FOREIGN KEY ("CaseResearchId") REFERENCES "CaseResearch" ("Id"),
    CONSTRAINT "CK_CaseFile_ExactlyOneParent" CHECK (num_nonnulls("CaseNoteId", "CaseResearchId") = 1)
);
COMMENT ON TABLE "CaseFile" IS 'Files attached to a case, with the bytes in Object.';
```

## CaseFile indexes

```sql
CREATE INDEX "IX_CaseFile_CaseId" ON "CaseFile" USING btree ("CaseId");
CREATE INDEX "IX_CaseFile_CaseKey_CaseKeyValue" ON "CaseFile" USING btree ("CaseKey", "CaseKeyValue");
CREATE INDEX "IX_CaseFile_CaseNoteId" ON "CaseFile" USING btree ("CaseNoteId");
CREATE INDEX "IX_CaseFile_CaseResearchId" ON "CaseFile" USING btree ("CaseResearchId");
```

## CaseFile relationships

The CaseFile table joins to these tables:

```text
"CaseFile"."CaseId" = "Case"."Id" (declared, many to one)
"CaseFile"."CaseNoteId" = "CaseNote"."Id" (declared, many to zero or one)
"CaseFile"."CaseResearchId" = "CaseResearch"."Id" (declared, many to zero or one)
```

The diagram of the CaseFile table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseFile {
        int Id PK
        int CaseId FK
        int CaseNoteId FK
        int CaseResearchId FK
    }
    CaseNote {
        int Id PK
    }
    CaseResearch {
        int Id PK
    }
    CaseFile }o--|| Case : "CaseId = Id, declared"
    CaseFile }o--o| CaseNote : "CaseNoteId = Id, declared"
    CaseFile }o--o| CaseResearch : "CaseResearchId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## CaseFile code

The CaseFile table is mapped by the class `Jube.Data.Poco.CaseFile` in `Jube.Data/Poco/CaseFile.cs`.
