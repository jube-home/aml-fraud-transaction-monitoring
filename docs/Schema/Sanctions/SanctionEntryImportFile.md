---
layout: default
title: SanctionEntryImportFile
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionEntryImportFile

The bytes of a sanctions file uploaded for import, held only while its import is pending or running. When the import ends the content is emptied and the row is kept.

The SanctionEntryImportFile table is in the Sanctions area of the database schema and has 4 columns.

Dynamic SQL may not read the SanctionEntryImportFile table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SanctionEntryImportFile columns

```sql
CREATE TABLE "SanctionEntryImportFile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SanctionEntryImportId" integer NOT NULL,
    -- The import the file belongs to, matching SanctionEntryImport.Id.
    "Content" bytea NOT NULL,
    -- The uploaded file as it was received, or nothing once its import has ended.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the file was uploaded.
    CONSTRAINT "PK_SanctionEntryImportFile" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SanctionEntryImportFile_SanctionEntryImport" FOREIGN KEY ("SanctionEntryImportId") REFERENCES "SanctionEntryImport" ("Id")
);
COMMENT ON TABLE "SanctionEntryImportFile" IS 'The bytes of a sanctions file uploaded for import, held only while its import is pending or running. When the import ends the content is emptied and the row is kept.';
```

## SanctionEntryImportFile indexes

```sql
CREATE UNIQUE INDEX "IX_SanctionEntryImportFile_SanctionEntryImportId" ON "SanctionEntryImportFile" USING btree ("SanctionEntryImportId");
```

## SanctionEntryImportFile relationships

The SanctionEntryImportFile table joins to these tables:

```text
"SanctionEntryImportFile"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, one to one, "SanctionEntryImportFile" not readable by dynamic SQL)
```

The diagram of the SanctionEntryImportFile table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntryImport {
        int Id PK
    }
    SanctionEntryImportFile["SanctionEntryImportFile (not readable by dynamic SQL)"] {
        int Id PK
        int SanctionEntryImportId FK, UK
    }
    SanctionEntryImportFile |o--|| SanctionEntryImport : "SanctionEntryImportId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionEntryImportFile". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionEntryImportFile code

The SanctionEntryImportFile table is mapped by the class `Jube.Data.Poco.SanctionEntryImportFile` in `Jube.Data/Poco/SanctionEntryImportFile.cs`.
