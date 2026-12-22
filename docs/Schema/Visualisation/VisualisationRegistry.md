---
layout: default
title: VisualisationRegistry
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistry

A dashboard: the grid a set of datasources are laid out on, with its column count and cell sizing.

The VisualisationRegistry table is in the Visualisation area of the database schema and has 22 columns.

Dynamic SQL may read the VisualisationRegistry table.

## VisualisationRegistry columns

```sql
CREATE TABLE "VisualisationRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "ImportId" integer,
    "ContextKindId" smallint DEFAULT (1),
    -- Where the visualisation is shown: 1 Directory, listed and recalled by the roles it is granted to, 2 Case, embedded as the dashboard of a Case. It replaces the former Show In Directory flag: a registry that was shown in the Directory is 1 and one that was not is 2. A registry shown in a Case receives the built-in SQL parameter @Id, the id of the Case, from which anything else is traced in the SQL.
    "Description" character varying(500),
    -- Optional free text the user enters to describe what this Visualisation Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
    "DefaultTemplateGuid" uuid,
    -- The Guid of the DefaultVisualisationRegistry template this dashboard was copied from when the default dashboards were provisioned or reset. Non-null means the dashboard is a default of the platform; NULL means a person created it, or it is a default the person edited and a reset kept as their own. Never changed by editing the dashboard and never shown in the form.
    CONSTRAINT "PK_VisualisationRegistry" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistry_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id"),
    CONSTRAINT "FK_VisualisationRegistry_TenantRegistryId_TenantRegistry_Id" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "VisualisationRegistry" IS 'A dashboard: the grid a set of datasources are laid out on, with its column count and cell sizing.';
```

## VisualisationRegistry indexes

```sql
CREATE INDEX "IX_VisualisationRegistry_Guid" ON "VisualisationRegistry" USING btree ("Guid");
CREATE INDEX "IX_VisualisationRegistry_ImportId" ON "VisualisationRegistry" USING btree ("ImportId");
CREATE UNIQUE INDEX "UX_VisualisationRegistry_TenantRegistryId_Name" ON "VisualisationRegistry" USING btree ("TenantRegistryId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## VisualisationRegistry relationships

The VisualisationRegistry table joins to these tables:

```text
"VisualisationRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the VisualisationRegistry table:

```text
"CaseWorkflowFilter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowFilterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasource"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryParameter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
"VisualisationRegistryParameterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
```

The VisualisationRegistry table is also joined to these tables, but the keys do not show which table holds the reference, so no cardinality is stated:

```text
"VisualisationRegistryRole"."VisualisationRegistryGuid" = "VisualisationRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown)
```

The diagram of the VisualisationRegistry table shows it with 8 of the 11 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    CaseWorkflowFilter {
        int VisualisationRegistryId
    }
    CaseWorkflowFilterVersion {
        int VisualisationRegistryId
    }
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
        int TenantRegistryId FK
        uuid Guid
        int ImportId FK
    }
    VisualisationRegistryDatasource {
        int VisualisationRegistryId FK
    }
    VisualisationRegistryParameter {
        int VisualisationRegistryId FK
    }
    VisualisationRegistryRole {
        uuid VisualisationRegistryGuid
    }
    VisualisationRegistryVersion {
        int VisualisationRegistryId FK
    }
    CaseWorkflowFilter }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
    CaseWorkflowFilterVersion }o..o| VisualisationRegistry : "VisualisationRegistryId = Id, by name"
    VisualisationRegistry }o--o| Import : "ImportId = Id, declared"
    VisualisationRegistry }o--o| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    VisualisationRegistryDatasource }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
    VisualisationRegistryParameter }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
    VisualisationRegistryRole }o..o{ VisualisationRegistry : "VisualisationRegistryGuid = Guid, mapped in code, direction unknown"
    VisualisationRegistryVersion }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
```

The diagram does not draw the other 3 related tables of the VisualisationRegistry table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## VisualisationRegistry code

The VisualisationRegistry table is mapped by the class `Jube.Data.Poco.VisualisationRegistry` in `Jube.Data/Poco/VisualisationRegistry.cs`.
