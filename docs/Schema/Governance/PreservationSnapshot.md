---
layout: default
title: PreservationSnapshot
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PreservationSnapshot

A point in time export of a tenant's whole configuration, taken by hand from the Preservation page or automatically before a change, and able to be restored. Restoring removes anything the snapshot body does not hold, so every switch is exported whether or not it makes the body large. SnapshotSourceId says what caused it to be taken.

The PreservationSnapshot table is in the Governance area of the database schema and has 18 columns.

Dynamic SQL may read the PreservationSnapshot table.

## PreservationSnapshot columns

```sql
CREATE TABLE "PreservationSnapshot" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid,
    "TenantRegistryId" integer NOT NULL,
    "SnapshotSourceId" smallint NOT NULL,
    -- What caused the snapshot. 1=Preservation page, a person acting directly, which is the only source that requires the snapshot permission; 2=Model synchronisation; 3=AskJooby, taken automatically before the assistant changes configuration; 4=Before import, taken automatically before a .jemp package or a snapshot is imported, so the import can be undone.
    "Name" text,
    "Json" jsonb,
    "ExportVersion" integer,
    "ExportGuid" uuid,
    "EntityAnalysisModelCount" integer,
    "Bytes" bigint,
    "InError" smallint,
    "ErrorStack" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    CONSTRAINT "PK_PreservationSnapshot" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "PreservationSnapshot" IS 'A point in time export of a tenant''s whole configuration, taken by hand from the Preservation page or automatically before a change, and able to be restored. Restoring removes anything the snapshot body does not hold, so every switch is exported whether or not it makes the body large. SnapshotSourceId says what caused it to be taken.';
```

## PreservationSnapshot indexes

```sql
CREATE INDEX "IX_PreservationSnapshot_Json" ON "PreservationSnapshot" USING gin ("Json" jsonb_path_ops);
CREATE INDEX "IX_PreservationSnapshot_TenantRegistryId_CreatedDate" ON "PreservationSnapshot" USING btree ("TenantRegistryId", "CreatedDate" DESC);
CREATE INDEX "IX_PreservationSnapshot_TenantRegistryId_SnapshotSourceId" ON "PreservationSnapshot" USING btree ("TenantRegistryId", "SnapshotSourceId");
```

## PreservationSnapshot relationships

The PreservationSnapshot table joins to these tables:

```text
"PreservationSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the PreservationSnapshot table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PreservationSnapshot {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    PreservationSnapshot }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PreservationSnapshot code

The PreservationSnapshot table is mapped by the class `Jube.Data.Poco.PreservationSnapshot` in `Jube.Data/Poco/PreservationSnapshot.cs`.
