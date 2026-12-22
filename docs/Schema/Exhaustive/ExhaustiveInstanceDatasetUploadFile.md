---
layout: default
title: ExhaustiveInstanceDatasetUploadFile
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceDatasetUploadFile

The bytes of an uploaded Exhaustive training dataset, held only while its upload is pending or running. When the upload ends the content is emptied and the row is kept.

The ExhaustiveInstanceDatasetUploadFile table is in the Exhaustive area of the database schema and has 7 columns.

Dynamic SQL may not read the ExhaustiveInstanceDatasetUploadFile table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceDatasetUploadFile columns

```sql
CREATE TABLE "ExhaustiveInstanceDatasetUploadFile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ExhaustiveInstanceDatasetUploadId" integer NOT NULL,
    -- The upload the bytes belong to, matching ExhaustiveInstanceDatasetUpload.Id.
    "Content" bytea NOT NULL,
    -- The upload as it was received, or nothing once it has been read.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the upload was received.
    "Deleted" smallint,
    -- 1 once the upload the bytes belong to has been logically deleted, in which case the content is emptied in the same statement because bytes are not kept for a deleted upload; null or 0 while it is live.
    "DeletedUser" character varying(256),
    -- The user who logically deleted the upload the bytes belong to.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the upload the bytes belong to was logically deleted.
    CONSTRAINT "PK_ExhaustiveInstanceDatasetUploadFile" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EIDUFile_Upload" FOREIGN KEY ("ExhaustiveInstanceDatasetUploadId") REFERENCES "ExhaustiveInstanceDatasetUpload" ("Id")
);
COMMENT ON TABLE "ExhaustiveInstanceDatasetUploadFile" IS 'The bytes of an uploaded Exhaustive training dataset, held only while its upload is pending or running. When the upload ends the content is emptied and the row is kept.';
```

## ExhaustiveInstanceDatasetUploadFile indexes

```sql
CREATE UNIQUE INDEX "IX_EIDUFile_UploadId" ON "ExhaustiveInstanceDatasetUploadFile" USING btree ("ExhaustiveInstanceDatasetUploadId");
```

## ExhaustiveInstanceDatasetUploadFile relationships

The ExhaustiveInstanceDatasetUploadFile table joins to these tables:

```text
"ExhaustiveInstanceDatasetUploadFile"."ExhaustiveInstanceDatasetUploadId" = "ExhaustiveInstanceDatasetUpload"."Id" (declared, one to one, "ExhaustiveInstanceDatasetUploadFile" not readable by dynamic SQL, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceDatasetUploadFile table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceDatasetUpload["ExhaustiveInstanceDatasetUpload (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceDatasetUploadFile["ExhaustiveInstanceDatasetUploadFile (not readable by dynamic SQL)"] {
        int Id PK
        int ExhaustiveInstanceDatasetUploadId FK, UK
    }
    ExhaustiveInstanceDatasetUploadFile |o--|| ExhaustiveInstanceDatasetUpload : "ExhaustiveInstanceDatasetUploadId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceDatasetUpload", "ExhaustiveInstanceDatasetUploadFile". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceDatasetUploadFile code

The ExhaustiveInstanceDatasetUploadFile table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceDatasetUploadFile` in `Jube.Data/Poco/ExhaustiveInstanceDatasetUploadFile.cs`.
