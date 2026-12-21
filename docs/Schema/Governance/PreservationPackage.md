---
layout: default
title: PreservationPackage
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PreservationPackage

One row for each Preservation package held for a background job, either uploaded in pieces to be previewed or imported, or produced by an export to be downloaded in pieces. The bytes are in PreservationPackageChunk and are emptied when the package is no longer needed or expires.

The PreservationPackage table is in the Governance area of the database schema and has 18 columns.

Dynamic SQL may not read the PreservationPackage table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PreservationPackage columns

```sql
CREATE TABLE "PreservationPackage" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the package.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the package belongs to.
    "PreservationPackageSourceId" smallint NOT NULL,
    -- Enumeration (PreservationPackageSource): 1 Upload, sent by a user; 2 Export, produced by an export job.
    "StatusId" smallint NOT NULL,
    -- Enumeration (PreservationPackageStatus): 1 Receiving, pieces are still arriving; 2 Complete; 3 Emptied, the content has been removed and the rows are kept.
    "FileName" character varying(256),
    -- The final segment of the file name, for information only; it is never used as a path.
    "SizeBytes" bigint NOT NULL,
    -- The declared size of an uploaded package or the size of an exported one, in bytes.
    "ReceivedBytes" bigint DEFAULT (0) NOT NULL,
    -- The number of bytes stored so far.
    "ChunkBytes" integer NOT NULL,
    -- The piece size fixed when the package was created, in bytes.
    "ChunkCount" integer NOT NULL,
    -- The number of pieces the package is made of.
    "ReceivedChunks" integer DEFAULT (0) NOT NULL,
    -- The number of pieces stored, which is also the next piece sequence expected.
    "CreatedUser" character varying(256) NOT NULL,
    -- The user who created the package; only this user may add to, read or delete it.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the package was created.
    "CompletedDate" timestamp without time zone,
    -- UTC. When the last piece was confirmed.
    "ExpiryDate" timestamp without time zone NOT NULL,
    -- UTC. When the content of the package is emptied if it has not been emptied before.
    "Deleted" smallint,
    -- 1 once the package has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.
    "DeletedUser" character varying(256),
    -- The user who logically deleted the package.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the package was logically deleted.
    CONSTRAINT "PK_PreservationPackage" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PreservationPackage_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "PreservationPackage" IS 'One row for each Preservation package held for a background job, either uploaded in pieces to be previewed or imported, or produced by an export to be downloaded in pieces. The bytes are in PreservationPackageChunk and are emptied when the package is no longer needed or expires.';
```

## PreservationPackage indexes

```sql
CREATE UNIQUE INDEX "IX_PreservationPackage_Guid" ON "PreservationPackage" USING btree ("Guid") WHERE COALESCE("Deleted", 0) = 0;
CREATE INDEX "IX_PreservationPackage_StatusId_ExpiryDate" ON "PreservationPackage" USING btree ("StatusId", "ExpiryDate");
CREATE INDEX "IX_PreservationPackage_TenantRegistryId_StatusId" ON "PreservationPackage" USING btree ("TenantRegistryId", "StatusId");
```

## PreservationPackage relationships

The PreservationPackage table joins to these tables:

```text
"PreservationPackage"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationPackage" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the PreservationPackage table:

```text
"PreservationOperation"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to zero or one, "PreservationOperation" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
"PreservationPackageChunk"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to one, "PreservationPackageChunk" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
```

The diagram of the PreservationPackage table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PreservationOperation["PreservationOperation (not readable by dynamic SQL)"] {
        int PreservationPackageId FK
    }
    PreservationPackage["PreservationPackage (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    PreservationPackageChunk["PreservationPackageChunk (not readable by dynamic SQL)"] {
        int PreservationPackageId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    PreservationOperation }o--o| PreservationPackage : "PreservationPackageId = Id, declared, not readable by dynamic SQL"
    PreservationPackage }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    PreservationPackageChunk }o--|| PreservationPackage : "PreservationPackageId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PreservationOperation", "PreservationPackage", "PreservationPackageChunk", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PreservationPackage code

The PreservationPackage table is mapped by the class `Jube.Data.Poco.PreservationPackage` in `Jube.Data/Poco/PreservationPackage.cs`.
