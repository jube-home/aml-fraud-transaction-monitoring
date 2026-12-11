---
layout: default
title: ArchiveTag
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveTag

Tags applied to an archived invocation after the fact, by a user or by the tagging pipeline. One row per tag per entry.

The ArchiveTag table is in the Archive area of the database schema and has 9 columns.

Dynamic SQL may read the ArchiveTag table.

## ArchiveTag columns

```sql
CREATE TABLE "ArchiveTag" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "Name" text NOT NULL,
    "Version" integer NOT NULL,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    CONSTRAINT "PK_ArchiveTag" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ArchiveTag" IS 'Tags applied to an archived invocation after the fact, by a user or by the tagging pipeline. One row per tag per entry.';
```

## ArchiveTag indexes

```sql
CREATE INDEX "IX_ArchiveTag_EntityAnalysisModelInstanceEntryGuid_Deleted" ON "ArchiveTag" USING btree ("EntityAnalysisModelInstanceEntryGuid", "Deleted") INCLUDE ("Name");
```

## ArchiveTag relationships

These tables join to the ArchiveTag table:

```text
"ArchiveTagVersion"."ArchiveTagId" = "ArchiveTag"."Id" (declared, many to zero or one)
```

The diagram of the ArchiveTag table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveTag {
        int Id PK
    }
    ArchiveTagVersion {
        int ArchiveTagId FK
    }
    ArchiveTagVersion }o--o| ArchiveTag : "ArchiveTagId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ArchiveTag code

The ArchiveTag table is mapped by the class `Jube.Data.Poco.ArchiveTag` in `Jube.Data/Poco/ArchiveTag.cs`.
