---
layout: default
title: PreservationOperation
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PreservationOperation

One row for each Preservation import preview, import or export run as a background job, carrying its status and outcome. The password is never stored; the key of the one package is held wrapped only while the operation is pending or running.

The PreservationOperation table is in the Governance area of the database schema and has 23 columns.

Dynamic SQL may not read the PreservationOperation table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## PreservationOperation columns

```sql
CREATE TABLE "PreservationOperation" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the operation.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the operation acts on.
    "PreservationOperationKindId" smallint NOT NULL,
    -- Enumeration (PreservationOperationKind): 1 ImportPreview; 2 Import; 3 Export.
    "StatusId" smallint NOT NULL,
    -- Enumeration (PreservationOperationStatus): 1 Pending; 2 Running; 3 Succeeded; 4 Rejected, the package or the request was refused and nothing changed; 5 Failed, it could not be completed; 6 Cancelled.
    "PreservationPackageId" integer,
    -- The uploaded package that is read, or the package an export produced, matching PreservationPackage.Id.
    "OptionsJson" jsonb,
    -- The options of the operation: whether invalid process definitions are skipped, or the export switches and the package header. Never a password.
    "ProtectedKey" text,
    -- The key of the one package, wrapped under a server secret and bound to this operation. Empty as soon as the operation is no longer pending or running.
    "Culture" character varying(32),
    -- The language of the user who started the operation, in which its sentences are written.
    "ResultJson" jsonb,
    -- The result of a succeeded operation, or the refusal of a rejected one.
    "ErrorMessage" character varying(256),
    -- For a failed operation, a plain sentence saying why. Never database error text.
    "CancelRequested" smallint,
    -- 1 when the user has asked a running operation to stop.
    "ImportId" integer,
    -- The Import row the operation wrote, matching Import.Id, when there is one.
    "ExportId" integer,
    -- The Export row the operation wrote, matching Export.Id, when there is one.
    "CreatedUser" character varying(256) NOT NULL,
    -- The user who started the operation, as whom it runs.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the operation was started.
    "StartDate" timestamp without time zone,
    -- UTC. When a node began the operation.
    "EndDate" timestamp without time zone,
    -- UTC. When the operation ended, whatever the outcome.
    "HeartbeatDate" timestamp without time zone,
    -- UTC. The last time the node running the operation reported that it was alive; a running operation whose heartbeat is old is failed as stale.
    "ClaimedBy" character varying(450),
    -- The node that claimed the operation.
    "Deleted" smallint,
    -- 1 once the operation has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.
    "DeletedUser" character varying(256),
    -- The user who logically deleted the operation.
    "DeletedDate" timestamp without time zone,
    -- UTC. When the operation was logically deleted.
    CONSTRAINT "PK_PreservationOperation" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PreservationOperation_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id"),
    CONSTRAINT "FK_PreservationOperation_PreservationPackage" FOREIGN KEY ("PreservationPackageId") REFERENCES "PreservationPackage" ("Id")
);
COMMENT ON TABLE "PreservationOperation" IS 'One row for each Preservation import preview, import or export run as a background job, carrying its status and outcome. The password is never stored; the key of the one package is held wrapped only while the operation is pending or running.';
```

## PreservationOperation indexes

```sql
CREATE UNIQUE INDEX "IX_PreservationOperation_Guid" ON "PreservationOperation" USING btree ("Guid") WHERE COALESCE("Deleted", 0) = 0;
CREATE INDEX "IX_PreservationOperation_StatusId" ON "PreservationOperation" USING btree ("StatusId");
CREATE INDEX "IX_PreservationOperation_TenantRegistryId_StatusId" ON "PreservationOperation" USING btree ("TenantRegistryId", "StatusId");
```

## PreservationOperation relationships

The PreservationOperation table joins to these tables:

```text
"PreservationOperation"."ExportId" = "Export"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"PreservationOperation"."ImportId" = "Import"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"PreservationOperation"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to zero or one, "PreservationOperation" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
"PreservationOperation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationOperation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the PreservationOperation table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Export {
        int Id PK
    }
    Import {
        int Id PK
    }
    PreservationOperation["PreservationOperation (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId FK
        int PreservationPackageId FK
        int ImportId
        int ExportId
    }
    PreservationPackage["PreservationPackage (not readable by dynamic SQL)"] {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    PreservationOperation }o..o| Export : "ExportId = Id, by name, not readable by dynamic SQL"
    PreservationOperation }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    PreservationOperation }o--o| PreservationPackage : "PreservationPackageId = Id, declared, not readable by dynamic SQL"
    PreservationOperation }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "PreservationOperation", "PreservationPackage", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PreservationOperation code

The PreservationOperation table is mapped by the class `Jube.Data.Poco.PreservationOperation` in `Jube.Data/Poco/PreservationOperation.cs`.
