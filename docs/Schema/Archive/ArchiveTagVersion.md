---
layout: default
title: ArchiveTagVersion
parent: Archive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ArchiveTagVersion

Superseded ArchiveTag rows. The live tags are in ArchiveTag.

The ArchiveTagVersion table is in the Archive area of the database schema and has 7 columns.

Dynamic SQL may read the ArchiveTagVersion table.

## ArchiveTagVersion columns

```sql
CREATE TABLE "ArchiveTagVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ArchiveTagId" integer,
    "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
    "Name" text NOT NULL,
    "Version" integer NOT NULL,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    CONSTRAINT "PK_ArchiveTagVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ArchiveTagVersion_ArchiveTagId_ArchiveTag_Id" FOREIGN KEY ("ArchiveTagId") REFERENCES "ArchiveTag" ("Id")
);
COMMENT ON TABLE "ArchiveTagVersion" IS 'Superseded ArchiveTag rows. The live tags are in ArchiveTag.';
```

## ArchiveTagVersion indexes

```sql
CREATE INDEX "IX_ArchiveTagVersion_ArchiveTagId" ON "ArchiveTagVersion" USING btree ("ArchiveTagId");
CREATE INDEX "IX_ArchiveTagVersion_EntityAnalysisModelInstanceEntryGuid_Name" ON "ArchiveTagVersion" USING btree ("EntityAnalysisModelInstanceEntryGuid", "Name");
```

## ArchiveTagVersion relationships

The ArchiveTagVersion table joins to these tables:

```text
"ArchiveTagVersion"."ArchiveTagId" = "ArchiveTag"."Id" (declared, many to zero or one)
```

The diagram of the ArchiveTagVersion table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ArchiveTag {
        int Id PK
    }
    ArchiveTagVersion {
        int Id PK
        int ArchiveTagId FK
    }
    ArchiveTagVersion }o--o| ArchiveTag : "ArchiveTagId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## ArchiveTagVersion code

The ArchiveTagVersion table is mapped by the class `Jube.Data.Poco.ArchiveTagVersion` in `Jube.Data/Poco/ArchiveTagVersion.cs`.
