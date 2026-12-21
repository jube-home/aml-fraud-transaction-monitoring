---
layout: default
title: PreservationDiff
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# PreservationDiff

One comparison of a tenant's configuration, kept as an audit of what was compared and what differed: two snapshots, a snapshot against the live tenant, or the live tenant against a .jemp package about to be imported. Json holds the full result as plain json so it reads exactly as it was produced. Replaces the former ExportPeek table: rows written before DiffKindId existed have a NULL DiffKindId and are peeks, a readable rendering of what an export would contain, with no left or right side.

The PreservationDiff table is in the Governance area of the database schema and has 16 columns.

Dynamic SQL may read the PreservationDiff table.

## PreservationDiff columns

```sql
CREATE TABLE "PreservationDiff" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    "Guid" uuid,
    "InError" smallint,
    "ErrorStack" text,
    "CreatedUser" text,
    "CreatedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "Json" json,
    "DiffKindId" smallint,
    -- What was compared, an enumeration id: 1=Two snapshots, 2=A snapshot against the live tenant, 3=The live tenant against a .jemp package an import was previewed for, 4=The live tenant against a snapshot a restore was previewed for. NULL means a legacy peek that predates the diff.
    "LeftSnapshotId" integer,
    -- The snapshot on the left (the earlier state) of the comparison. NULL when the left side is the live tenant or the row is a legacy peek.
    "RightSnapshotId" integer,
    -- The snapshot on the right (the later state, or the state being moved to) of the comparison. NULL when the right side is the live tenant or a .jemp package, or the row is a legacy peek.
    "RightLabel" text,
    -- A human label for a right side that is not a snapshot, such as the guid of the .jemp package a preview was made for. NULL otherwise.
    "AddedCount" integer,
    -- How many entities exist on the right but not the left, counting every nested entity of an added entity. NULL for a legacy peek.
    "RemovedCount" integer,
    -- How many entities exist on the left but not the right, counting every nested entity of a removed entity. NULL for a legacy peek.
    "ChangedCount" integer,
    -- How many entities exist on both sides with at least one property differing, ignoring identifiers, audit stamps and references to other entities. NULL for a legacy peek.
    CONSTRAINT "PK_ExportPeek" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExportPeek_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "PreservationDiff" IS 'One comparison of a tenant''s configuration, kept as an audit of what was compared and what differed: two snapshots, a snapshot against the live tenant, or the live tenant against a .jemp package about to be imported. Json holds the full result as plain json so it reads exactly as it was produced. Replaces the former ExportPeek table: rows written before DiffKindId existed have a NULL DiffKindId and are peeks, a readable rendering of what an export would contain, with no left or right side.';
```

## PreservationDiff indexes

```sql
CREATE INDEX "IX_ExportPeek_Guid" ON "PreservationDiff" USING btree ("Guid");
CREATE INDEX "IX_PreservationDiff_TenantRegistryId_CreatedDate" ON "PreservationDiff" USING btree ("TenantRegistryId", "CreatedDate" DESC);
```

## PreservationDiff relationships

The PreservationDiff table joins to these tables:

```text
"PreservationDiff"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the PreservationDiff table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    PreservationDiff {
        int Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    PreservationDiff }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## PreservationDiff code

The PreservationDiff table is mapped by the class `Jube.Data.Poco.PreservationDiff` in `Jube.Data/Poco/PreservationDiff.cs`.
