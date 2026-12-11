---
layout: default
title: SanctionEntryImport
parent: Sanctions Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SanctionEntryImport

One import of a sanction source, counting what was inserted, revived, left unchanged, removed and rejected, with the error if it failed.

The SanctionEntryImport table is in the Sanctions area of the database schema and has 19 columns.

Dynamic SQL may read the SanctionEntryImport table.

## SanctionEntryImport columns

```sql
CREATE TABLE "SanctionEntryImport" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "SanctionEntrySourceId" integer,
    "StartDate" timestamp without time zone,
    "EndDate" timestamp without time zone,
    "TotalRows" integer,
    "InsertedCount" integer,
    "RevivedCount" integer,
    "UnchangedCount" integer,
    "RemovedCount" integer,
    "RejectedCount" integer,
    "Successful" smallint,
    "ErrorMessage" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "Guid" uuid,
    -- The public identity of the import.
    "StatusId" smallint,
    -- Enumeration (SanctionEntryImportStatus): 1 Pending, an uploaded file waiting to be imported; 2 Running; 3 Succeeded; 4 Failed. Successful is 1 only for a status of 3.
    "FileName" character varying(260),
    -- The name of the uploaded file. Empty for a list downloaded by the sanctions loader.
    "HeartbeatDate" timestamp without time zone,
    -- UTC. The last time the node importing an uploaded file reported progress; a running upload whose heartbeat is old is failed as stale.
    "ClaimedBy" character varying(450),
    -- The node that claimed an uploaded file to import it. Empty for a list downloaded by the sanctions loader.
    CONSTRAINT "PK_SanctionEntryImport" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SanctionEntryImport_SanctionEntrySourceId_SanctionEntrySourc" FOREIGN KEY ("SanctionEntrySourceId") REFERENCES "SanctionEntrySource" ("Id")
);
COMMENT ON TABLE "SanctionEntryImport" IS 'One import of a sanction source, counting what was inserted, revived, left unchanged, removed and rejected, with the error if it failed.';
```

## SanctionEntryImport indexes

```sql
CREATE INDEX "IX_SanctionEntryImport_Guid" ON "SanctionEntryImport" USING btree ("Guid");
CREATE INDEX "IX_SanctionEntryImport_SanctionEntrySourceId" ON "SanctionEntryImport" USING btree ("SanctionEntrySourceId");
CREATE INDEX "IX_SanctionEntryImport_StatusId" ON "SanctionEntryImport" USING btree ("StatusId");
```

## SanctionEntryImport relationships

The SanctionEntryImport table joins to these tables:

```text
"SanctionEntryImport"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
```

These tables join to the SanctionEntryImport table:

```text
"SanctionEntryImportFile"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, one to one, "SanctionEntryImportFile" not readable by dynamic SQL)
"SanctionEntryRejection"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, many to zero or one)
```

The diagram of the SanctionEntryImport table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SanctionEntryImport {
        int Id PK
        int SanctionEntrySourceId FK
    }
    SanctionEntryImportFile["SanctionEntryImportFile (not readable by dynamic SQL)"] {
        int SanctionEntryImportId FK, UK
    }
    SanctionEntryRejection {
        int SanctionEntryImportId FK
    }
    SanctionEntrySource {
        int Id PK
    }
    SanctionEntryImport }o--o| SanctionEntrySource : "SanctionEntrySourceId = Id, declared"
    SanctionEntryImportFile |o--|| SanctionEntryImport : "SanctionEntryImportId = Id, declared, not readable by dynamic SQL"
    SanctionEntryRejection }o--o| SanctionEntryImport : "SanctionEntryImportId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionEntryImportFile". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SanctionEntryImport code

The SanctionEntryImport table is mapped by the class `Jube.Data.Poco.SanctionEntryImport` in `Jube.Data/Poco/SanctionEntryImport.cs`.
