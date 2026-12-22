---
layout: default
title: VisualisationRegistryDatasourceVersion
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryDatasourceVersion

Audit history for VisualisationRegistryDatasource. On update the superseded VisualisationRegistryDatasource row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryDatasourceId points back at the live row. See VisualisationRegistryDatasource for what the columns mean.

The VisualisationRegistryDatasourceVersion table is in the Visualisation area of the database schema and has 29 columns.

Dynamic SQL may read the VisualisationRegistryDatasourceVersion table.

## VisualisationRegistryDatasourceVersion columns

VisualisationRegistryDatasourceVersion: columns 1 to 15 of 29.

```sql
CREATE TABLE "VisualisationRegistryDatasourceVersion" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "VisualisationRegistryDatasourceId" integer,
    "VisualisationRegistryId" integer,
    "Name" text,
    "Active" smallint,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "Locked" smallint,
    -- Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" text,
    "Deleted" smallint,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedUser" text,
    "DeletedDate" timestamp without time zone,
    "InheritedId" integer,
    "Version" integer
);
COMMENT ON TABLE "VisualisationRegistryDatasourceVersion" IS 'Audit history for VisualisationRegistryDatasource. On update the superseded VisualisationRegistryDatasource row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. VisualisationRegistryDatasourceId points back at the live row. See VisualisationRegistryDatasource for what the columns mean.';
```

VisualisationRegistryDatasourceVersion: columns 16 to 29 of 29.

```sql
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "VisualisationTypeId" smallint;
-- How VisualisationText is rendered for this datasource. 1=Kendo chart built from the Javascript configuration in VisualisationText, 2=map Javascript, 3=HTML. Only validated when IncludeDisplay is set, so a datasource that feeds a grid rather than a display may hold 0.
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "Command" text;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "VisualisationText" text;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "Priority" integer;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "IncludeGrid" smallint;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "IncludeDisplay" smallint;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "ColumnSpan" integer;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "RowSpan" integer;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "Guid" uuid;
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "DisplayKindId" integer;
-- The DisplayKindId the Datasource held at this version. See the same column on VisualisationRegistryDatasource.
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "TemplateText" text;
-- The TemplateText the Datasource held at this version. See the same column on VisualisationRegistryDatasource.
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "Description" character varying(500);
-- The Description the Visualisation Registry Datasource carried at the moment this superseded version was copied out of the live row in VisualisationRegistryDatasource.
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "ColumnStart" integer;
-- The ColumnStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD COLUMN "RowStart" integer;
-- The RowStart the Datasource held at this version. See the same column on VisualisationRegistryDatasource.
```

VisualisationRegistryDatasourceVersion: constraints.

```sql
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD CONSTRAINT "PK_VisualisationRegistryDatasourceVersion" PRIMARY KEY ("Id");
ALTER TABLE "VisualisationRegistryDatasourceVersion" ADD CONSTRAINT "FK_VisualisationRegistryDatasourceVersion_VisualisationRegistry" FOREIGN KEY ("VisualisationRegistryDatasourceId") REFERENCES "VisualisationRegistryDatasource" ("Id");
```

## VisualisationRegistryDatasourceVersion indexes

The VisualisationRegistryDatasourceVersion table has no indexes other than those that enforce its primary key and unique constraints, which are in the table definition above.

## VisualisationRegistryDatasourceVersion relationships

The VisualisationRegistryDatasourceVersion table joins to these tables:

```text
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryDatasourceVersion table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    VisualisationRegistry {
        int Id PK
    }
    VisualisationRegistryDatasource {
        int Id PK
    }
    VisualisationRegistryDatasourceVersion {
        int Id PK
        int VisualisationRegistryDatasourceId FK
        int VisualisationRegistryId
    }
    VisualisationRegistryDatasourceVersion }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
    VisualisationRegistryDatasourceVersion }o--o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryDatasourceVersion code

The VisualisationRegistryDatasourceVersion table is mapped by the class `Jube.Data.Poco.VisualisationRegistryDatasourceVersion` in `Jube.Data/Poco/VisualisationRegistryDatasourceVersion.cs`.
