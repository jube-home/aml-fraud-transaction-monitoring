---
layout: default
title: SanctionEntry
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionEntry

One sanction list entry, with the element value that is screened against, the reference it came from and the payload behind it, hashed so a reimport can tell an unchanged entry from a new one.

The SanctionEntry table is in the Sanctions area of the database schema and has 12 columns.

Dynamic SQL may read the SanctionEntry table.

## SanctionEntry columns

```sql
CREATE TABLE "SanctionEntry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SanctionEntryElementValue" text,
    "CreatedDate" timestamp without time zone,
    "SanctionEntrySourceId" integer,
    "SanctionEntryReference" text,
    "SanctionPayload" text,
    "SanctionEntryHash" text,
    -- Upper case hexadecimal SHA-256 of the source id, element value and reference joined without a separator. An import matches entries it already holds by this value.
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "LastImportId" integer,
    -- The SanctionEntryImport in which this entry was last inserted or revived. Entries changed after the last rescreen are the ones rescreened.
    CONSTRAINT "PK_SanctionEntry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SanctionEntry_SanctionEntrySourceId_SanctionEntrySource_Id" FOREIGN KEY ("SanctionEntrySourceId") REFERENCES "SanctionEntrySource" ("Id")
);
COMMENT ON TABLE "SanctionEntry" IS 'One sanction list entry, with the element value that is screened against, the reference it came from and the payload behind it, hashed so a reimport can tell an unchanged entry from a new one.';
```

## SanctionEntry indexes

```sql
CREATE INDEX "IX_SanctionEntry_SanctionEntrySourceId" ON "SanctionEntry" USING btree ("SanctionEntrySourceId");
CREATE INDEX "IX_SanctionEntry_SanctionEntrySourceId_SanctionEntryHash" ON "SanctionEntry" USING btree ("SanctionEntrySourceId", "SanctionEntryHash");
```

## SanctionEntry relationships

The SanctionEntry table joins to these tables:

```text
"SanctionEntry"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
```

These tables join to the SanctionEntry table:

```text
"SanctionRescreenHit"."SanctionEntryId" = "SanctionEntry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
```

The diagram of the SanctionEntry table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntry {
        int Id PK
        int SanctionEntrySourceId FK
    }
    SanctionEntrySource {
        int Id PK
    }
    SanctionRescreenHit["SanctionRescreenHit (not readable by dynamic SQL)"] {
        int SanctionEntryId
    }
    SanctionEntry }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
    SanctionRescreenHit }o..|| SanctionEntry : "SanctionEntryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionRescreenHit". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionEntry code

The SanctionEntry table is mapped by the class `Jube.Data.Poco.SanctionEntry` in `Jube.Data/Poco/SanctionEntry.cs`.
