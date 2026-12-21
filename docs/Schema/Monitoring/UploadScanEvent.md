---
layout: default
title: UploadScanEvent
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# UploadScanEvent

One upload refused by the optional upload scan, or one reachability probe of the scanner that failed. Clean scans are not stored. No content and no file name is ever recorded.

The UploadScanEvent table is in the Monitoring area of the database schema and has 14 columns.

Dynamic SQL may not read the UploadScanEvent table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## UploadScanEvent columns

```sql
CREATE TABLE "UploadScanEvent" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the row.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the upload was refused or the probe failed.
    "TenantRegistryId" integer,
    -- The tenant of the user whose upload was refused. Null for the sanctions loader and for the probe.
    "CreatedUser" text,
    -- The user whose upload was refused. Null for the sanctions loader and for the probe.
    "SourceId" smallint NOT NULL,
    -- Where the content came from: 1 case file, 2 Ask Jooby file, 3 Exhaustive dataset, 4 sanctions list upload, 5 sanctions list download, 6 sanctions directory file, 7 preservation package, 8 List CSV, 9 Dictionary CSV, 10 process definition, 11 reachability probe.
    "OutcomeId" smallint NOT NULL,
    -- Why it was refused: 2 infected, 3 blocked by the gateway without a named threat, 4 scanner unavailable, 5 timed out, 6 too large to be scanned, 7 scanner error. 1 means clean and is never stored.
    "ProviderId" smallint NOT NULL,
    -- The scanner protocol in use: 1 ClamAv (clamd), 2 Icap.
    "SignatureName" character varying(128),
    -- The name the scanner gave the threat, when it gave one.
    "ContentSha256" character(64),
    -- The SHA-256 of the refused content in hexadecimal. Null for the probe and for content too large to be sent.
    "SizeBytes" bigint,
    -- The size of the refused content in bytes. Null for the probe.
    "Extension" character varying(16),
    -- The file extension only. The file name is never recorded.
    "DurationMilliseconds" integer NOT NULL,
    -- How long the scan or the probe took.
    "Instance" text NOT NULL,
    -- The host name of the node that made the scan.
    CONSTRAINT "PK_UploadScanEvent" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "UploadScanEvent" IS 'One upload refused by the optional upload scan, or one reachability probe of the scanner that failed. Clean scans are not stored. No content and no file name is ever recorded.';
```

## UploadScanEvent indexes

```sql
CREATE INDEX "IX_UploadScanEvent_CreatedDate" ON "UploadScanEvent" USING btree ("CreatedDate");
```

## UploadScanEvent relationships

The UploadScanEvent table joins to these tables:

```text
"UploadScanEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "UploadScanEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the UploadScanEvent table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    UploadScanEvent["UploadScanEvent (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    UploadScanEvent }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "UploadScanEvent". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## UploadScanEvent code

The UploadScanEvent table is mapped by the class `Jube.Data.Poco.UploadScanEvent` in `Jube.Data/Poco/UploadScanEvent.cs`.
