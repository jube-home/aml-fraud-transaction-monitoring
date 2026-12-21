---
layout: default
title: VisualisationRegistryVersion
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryVersion

Audit history for VisualisationRegistry. On update the superseded VisualisationRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryId points back at the live row. See VisualisationRegistry for what the columns mean.

The VisualisationRegistryVersion table is in the Visualisation area of the database schema and has 22 columns.

Dynamic SQL may read the VisualisationRegistryVersion table.

## VisualisationRegistryVersion columns

```sql
CREATE TABLE "VisualisationRegistryVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "VisualisationRegistryId" integer,
    "Name" text,
    "CreatedUser" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "ShowInDirectory" smallint,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "TenantRegistryId" integer,
    "Columns" integer,
    "ColumnWidth" integer,
    "RowHeight" integer,
    "Version" integer,
    "Guid" uuid,
    "ContextKindId" smallint,
    -- The value of ContextKindId at the time the version was recorded.
    "Description" character varying(500),
    -- The Description the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.
    "DefaultTemplateGuid" uuid,
    -- The DefaultTemplateGuid the Visualisation Registry carried at the moment this superseded version was copied out of the live row in VisualisationRegistry.
    CONSTRAINT "PK_VisualisationRegistryVersion" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistryVersion_VisualisationRegistryId_Visuali" FOREIGN KEY ("VisualisationRegistryId") REFERENCES "VisualisationRegistry" ("Id")
);
COMMENT ON TABLE "VisualisationRegistryVersion" IS 'Audit history for VisualisationRegistry. On update the superseded VisualisationRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryId points back at the live row. See VisualisationRegistry for what the columns mean.';
```

## VisualisationRegistryVersion indexes

```sql
CREATE INDEX "IX_VisualisationRegistryVersion_VisualisationRegistryId" ON "VisualisationRegistryVersion" USING btree ("VisualisationRegistryId");
```

## VisualisationRegistryVersion relationships

The VisualisationRegistryVersion table joins to these tables:

```text
"VisualisationRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistryVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
    }
    VisualisationRegistryVersion {
        int Id PK
        int VisualisationRegistryId FK
        int TenantRegistryId
    }
    VisualisationRegistryVersion }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    VisualisationRegistryVersion }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## VisualisationRegistryVersion code

The VisualisationRegistryVersion table is mapped by the class `Jube.Data.Poco.VisualisationRegistryVersion` in `Jube.Data/Poco/VisualisationRegistryVersion.cs`.
