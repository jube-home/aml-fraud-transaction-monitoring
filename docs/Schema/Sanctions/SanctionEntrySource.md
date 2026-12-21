---
layout: default
title: SanctionEntrySource
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionEntrySource

A sanction list source: where it is fetched from, how it is delimited, and which columns carry the screened string and the reference.

The SanctionEntrySource table is in the Sanctions area of the database schema and has 15 columns.

Dynamic SQL may read the SanctionEntrySource table.

## SanctionEntrySource columns

```sql
CREATE TABLE "SanctionEntrySource" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Name" text,
    "Severity" smallint,
    "DirectoryLocation" text,
    "Delimiter" text,
    "MultiPartStringIndex" text,
    "ReferenceIndex" smallint,
    "EnableDirectoryLocation" smallint,
    "EnableHttpLocation" smallint,
    "HttpLocation" text,
    "Skip" smallint,
    "AliasIndex" smallint,
    -- Zero based column holding other names of the same entity, separated by AliasSeparator. Each alias is loaded as its own sanction entry with the same reference as the entity. Null when the file has no alias column.
    "AliasSeparator" text,
    -- The text that separates the aliases inside the AliasIndex column, for example a semicolon. Defaults to a semicolon when AliasIndex is set and this is null.
    "FilterIndex" smallint,
    -- Zero based column to filter rows on, for example the entity type. Null loads every row.
    "FilterValues" text,
    -- Comma separated values of the FilterIndex column that are loaded, compared ignoring case. Rows with any other value are not loaded, and entries previously loaded for them are removed at the next load. Null or empty loads every row.
    CONSTRAINT "PK_SanctionEntrySource" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SanctionEntrySource" IS 'A sanction list source: where it is fetched from, how it is delimited, and which columns carry the screened string and the reference.';
```

## SanctionEntrySource indexes

The SanctionEntrySource table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## SanctionEntrySource relationships

These tables join to the SanctionEntrySource table:

```text
"SanctionEntry"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionEntryImport"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionEntryRejection"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionExemption"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL)
"SanctionRescreenHit"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
```

The diagram of the SanctionEntrySource table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntry {
        int SanctionEntrySourceId FK
    }
    SanctionEntryImport {
        int SanctionEntrySourceId FK
    }
    SanctionEntryRejection {
        int SanctionEntrySourceId FK
    }
    SanctionEntrySource {
        int Id PK
    }
    SanctionExemption["SanctionExemption (not readable by dynamic SQL)"] {
        int SanctionEntrySourceId
    }
    SanctionRescreenHit["SanctionRescreenHit (not readable by dynamic SQL)"] {
        int SanctionEntrySourceId
    }
    SanctionEntry }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
    SanctionEntryImport }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
    SanctionEntryRejection }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
    SanctionExemption }o..|| SanctionEntrySource : "SanctionEntrySourceId = Id, by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| SanctionEntrySource : "SanctionEntrySourceId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionExemption", "SanctionRescreenHit". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionEntrySource code

The SanctionEntrySource table is mapped by the class `Jube.Data.Poco.SanctionEntrySource` in `Jube.Data/Poco/SanctionEntrySource.cs`.
