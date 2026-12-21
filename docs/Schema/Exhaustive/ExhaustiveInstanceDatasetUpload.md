---
layout: default
title: ExhaustiveInstanceDatasetUpload
parent: Exhaustive Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ExhaustiveInstanceDatasetUpload

One row for each file or JSON body uploaded as an Exhaustive training dataset. The upload is stored and queued by the request, and a background job reads it into a dataset; this row carries the status and outcome of that reading.

The ExhaustiveInstanceDatasetUpload table is in the Exhaustive area of the database schema and has 20 columns.

Dynamic SQL may not read the ExhaustiveInstanceDatasetUpload table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ExhaustiveInstanceDatasetUpload columns

```sql
CREATE TABLE "ExhaustiveInstanceDatasetUpload" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the upload, used to follow it.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the upload and its dataset belong to.
    "DatasetKindId" smallint NOT NULL,
    -- Enumeration (DatasetKind): 0 Csv, the dataset is stored in ExhaustiveInstanceCsv; 1 Json, the dataset is stored in ExhaustiveInstanceJson.
    "Name" character varying(256) NOT NULL,
    -- The display name asked for. The dataset takes this name, with a numbered suffix when another dataset has taken it in the meantime.
    "Source" character varying(256),
    -- The file name of a CSV upload, reduced to its final path segment, or the source label of a JSON upload.
    "SizeBytes" bigint DEFAULT (0) NOT NULL,
    -- The number of bytes received.
    "StatusId" smallint NOT NULL,
    -- Enumeration (ExhaustiveInstanceDatasetUploadStatus): 1 Pending, stored and waiting to be read; 2 Running; 3 Succeeded, the dataset exists and awaits its mapping; 4 Rejected, the content failed validation and no dataset was stored; 5 Failed, the reading could not be completed.
    "ReportJson" jsonb,
    -- For a rejected upload, the validation errors and warnings as JSON.
    "ErrorMessage" character varying(256),
    -- For a failed upload, a plain sentence saying why. Never database error text.
    "DatasetId" integer,
    -- For a succeeded upload, the Id of the dataset in the store named by DatasetKindId.
    "CreatedUser" character varying(256),
    -- The user who uploaded, who becomes the creator of the dataset.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the upload was received.
    "StartDate" timestamp without time zone,
    -- UTC. When a node began reading the upload.
    "EndDate" timestamp without time zone,
    -- UTC. When the reading ended, whatever the outcome.
    "HeartbeatDate" timestamp without time zone,
    -- UTC. The last time the node reading the upload reported progress; a running upload whose heartbeat is old is failed as stale.
    "ClaimedBy" character varying(450),
    -- The node that claimed the upload to read it.
    "Deleted" smallint,
    -- 1 once the upload has been logically deleted, which a Preservation import does to every upload the tenant held before it restores the uploads the package carries; null or 0 while it is live. The application database role has no DELETE grant, so an upload is never removed physically by the application.
    "DeletedUser" character varying(256),
    -- The user who logically deleted the upload.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the upload was logically deleted.
    CONSTRAINT "PK_ExhaustiveInstanceDatasetUpload" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EIDU_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "ExhaustiveInstanceDatasetUpload" IS 'One row for each file or JSON body uploaded as an Exhaustive training dataset. The upload is stored and queued by the request, and a background job reads it into a dataset; this row carries the status and outcome of that reading.';
```

## ExhaustiveInstanceDatasetUpload indexes

```sql
CREATE UNIQUE INDEX "IX_EIDU_Guid" ON "ExhaustiveInstanceDatasetUpload" USING btree ("Guid") WHERE COALESCE("Deleted", 0) = 0;
CREATE INDEX "IX_EIDU_StatusId" ON "ExhaustiveInstanceDatasetUpload" USING btree ("StatusId");
CREATE INDEX "IX_EIDU_TenantRegistryId_StatusId" ON "ExhaustiveInstanceDatasetUpload" USING btree ("TenantRegistryId", "StatusId");
```

## ExhaustiveInstanceDatasetUpload relationships

The ExhaustiveInstanceDatasetUpload table joins to these tables:

```text
"ExhaustiveInstanceDatasetUpload"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the ExhaustiveInstanceDatasetUpload table:

```text
"ExhaustiveInstanceDatasetUploadFile"."ExhaustiveInstanceDatasetUploadId" = "ExhaustiveInstanceDatasetUpload"."Id" (declared, one to one, "ExhaustiveInstanceDatasetUploadFile" not readable by dynamic SQL, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL)
```

The diagram of the ExhaustiveInstanceDatasetUpload table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ExhaustiveInstanceDatasetUpload["ExhaustiveInstanceDatasetUpload (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
    }
    ExhaustiveInstanceDatasetUploadFile["ExhaustiveInstanceDatasetUploadFile (not readable by dynamic SQL)"] {
        int ExhaustiveInstanceDatasetUploadId FK, UK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ExhaustiveInstanceDatasetUpload }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    ExhaustiveInstanceDatasetUploadFile |o--|| ExhaustiveInstanceDatasetUpload : "ExhaustiveInstanceDatasetUploadId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceDatasetUpload", "ExhaustiveInstanceDatasetUploadFile", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ExhaustiveInstanceDatasetUpload code

The ExhaustiveInstanceDatasetUpload table is mapped by the class `Jube.Data.Poco.ExhaustiveInstanceDatasetUpload` in `Jube.Data/Poco/ExhaustiveInstanceDatasetUpload.cs`.
