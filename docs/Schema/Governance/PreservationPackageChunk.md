---
layout: default
title: PreservationPackageChunk
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PreservationPackageChunk

The bytes of a Preservation package, one row for each piece. The content is the encrypted package exactly as it travels and is emptied when the package is emptied.

The PreservationPackageChunk table is in the Governance area of the database schema and has 10 columns.

Dynamic SQL may not read the PreservationPackageChunk table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PreservationPackageChunk columns

```sql
CREATE TABLE "PreservationPackageChunk" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "PreservationPackageId" integer NOT NULL,
    -- The package the piece belongs to, matching PreservationPackage.Id.
    "Sequence" integer NOT NULL,
    -- The position of the piece in the package, from 0.
    "Content" bytea NOT NULL,
    -- The bytes of the piece, or nothing once the package has been emptied.
    "SizeBytes" integer NOT NULL,
    -- The length of the piece when it was stored.
    "Sha256" character varying(64) NOT NULL,
    -- The SHA-256 hash of the piece as lower case hexadecimal, so that a repeated send of the same piece is recognised.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the piece was stored.
    "Deleted" smallint,
    -- 1 once the piece has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.
    "DeletedUser" character varying(256),
    -- The user who logically deleted the piece.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the piece was logically deleted.
    CONSTRAINT "PK_PreservationPackageChunk" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PreservationPackageChunk_PreservationPackage" FOREIGN KEY ("PreservationPackageId") REFERENCES "PreservationPackage" ("Id")
);
COMMENT ON TABLE "PreservationPackageChunk" IS 'The bytes of a Preservation package, one row for each piece. The content is the encrypted package exactly as it travels and is emptied when the package is emptied.';
```

## PreservationPackageChunk indexes

```sql
CREATE UNIQUE INDEX "IX_PreservationPackageChunk_PackageId_Sequence" ON "PreservationPackageChunk" USING btree ("PreservationPackageId", "Sequence");
```

## PreservationPackageChunk relationships

The PreservationPackageChunk table joins to these tables:

```text
"PreservationPackageChunk"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to one, "PreservationPackageChunk" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
```

The diagram of the PreservationPackageChunk table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PreservationPackage["PreservationPackage (not readable by dynamic SQL)"] {
        int Id PK
    }
    PreservationPackageChunk["PreservationPackageChunk (not readable by dynamic SQL)"] {
        int Id PK
        int PreservationPackageId FK
    }
    PreservationPackageChunk }o--|| PreservationPackage : "PreservationPackageId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PreservationPackage", "PreservationPackageChunk". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PreservationPackageChunk code

The PreservationPackageChunk table is mapped by the class `Jube.Data.Poco.PreservationPackageChunk` in `Jube.Data/Poco/PreservationPackageChunk.cs`.
