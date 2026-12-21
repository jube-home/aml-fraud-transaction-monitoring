---
layout: default
title: SanctionEntryRejection
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionEntryRejection

One row a sanction import could not accept, with the raw data and the reason, so a bad source file can be diagnosed without rerunning it.

The SanctionEntryRejection table is in the Sanctions area of the database schema and has 7 columns.

Dynamic SQL may read the SanctionEntryRejection table.

## SanctionEntryRejection columns

```sql
CREATE TABLE "SanctionEntryRejection" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SanctionEntryImportId" integer,
    "SanctionEntrySourceId" integer,
    "RowNumber" integer,
    "RawData" text,
    "CreatedDate" timestamp without time zone,
    "ReasonId" integer,
    CONSTRAINT "PK_SanctionEntryRejection" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SanctionEntryRejection_SanctionEntryImportId_SanctionEntryIm" FOREIGN KEY ("SanctionEntryImportId") REFERENCES "SanctionEntryImport" ("Id"),
    CONSTRAINT "FK_SanctionEntryRejection_SanctionEntrySourceId_SanctionEntrySo" FOREIGN KEY ("SanctionEntrySourceId") REFERENCES "SanctionEntrySource" ("Id")
);
COMMENT ON TABLE "SanctionEntryRejection" IS 'One row a sanction import could not accept, with the raw data and the reason, so a bad source file can be diagnosed without rerunning it.';
```

## SanctionEntryRejection indexes

```sql
CREATE INDEX "IX_SanctionEntryRejection_SanctionEntryImportId" ON "SanctionEntryRejection" USING btree ("SanctionEntryImportId");
```

## SanctionEntryRejection relationships

The SanctionEntryRejection table joins to these tables:

```text
"SanctionEntryRejection"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, many to zero or one)
"SanctionEntryRejection"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
```

The diagram of the SanctionEntryRejection table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntryImport {
        int Id PK
    }
    SanctionEntryRejection {
        int Id PK
        int SanctionEntryImportId FK
        int SanctionEntrySourceId FK
    }
    SanctionEntrySource {
        int Id PK
    }
    SanctionEntryRejection }o--o| SanctionEntryImport : "SanctionEntryImportId = Id, declared"
    SanctionEntryRejection }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## SanctionEntryRejection code

The SanctionEntryRejection table is mapped by the class `Jube.Data.Poco.SanctionEntryRejection` in `Jube.Data/Poco/SanctionEntryRejection.cs`.
