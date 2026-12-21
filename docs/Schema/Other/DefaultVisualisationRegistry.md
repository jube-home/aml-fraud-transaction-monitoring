---
layout: default
title: DefaultVisualisationRegistry
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultVisualisationRegistry

A template of a dashboard the platform ships: the product copy of a VisualisationRegistry that is copied into a tenant when its administrator provisions the default dashboards. Global, so it holds no tenant, and written only when the database is migrated. Its parameters, datasources and series are in the three tables that follow. A copy into a tenant carries the Guid of its template in VisualisationRegistry.DefaultTemplateGuid.

The DefaultVisualisationRegistry table is in the Other area of the database schema and has 15 columns.

Dynamic SQL may not read the DefaultVisualisationRegistry table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultVisualisationRegistry columns

```sql
CREATE TABLE "DefaultVisualisationRegistry" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.
    "Key" character varying(200) NOT NULL,
    -- A readable dotted path that never changes, such as Cases.Registers. The stem of the localisation resource keys Key.Name and Key.Description.
    "Name" text NOT NULL,
    -- The English name the copy takes in a tenant when no localised name applies. Unique among the live dashboards of a tenant, so a copy whose name is already taken is suffixed (default).
    "Description" character varying(500),
    -- The English description the copy takes. Up to 500 characters.
    "ContextKindId" smallint DEFAULT (1) NOT NULL,
    -- Where the copy is shown: 1 Directory, 2 Case. See VisualisationRegistry.ContextKindId.
    "Columns" integer NOT NULL,
    -- The number of columns of the dashboard grid of the copy.
    "ColumnWidth" integer NOT NULL,
    -- The width of one grid column of the copy.
    "RowHeight" integer NOT NULL,
    -- The height of one grid row of the copy.
    "SortOrder" integer DEFAULT (0) NOT NULL,
    -- The order the templates are listed and copied in, ascending.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultVisualisationRegistry" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DefaultVisualisationRegistry" IS 'A template of a dashboard the platform ships: the product copy of a VisualisationRegistry that is copied into a tenant when its administrator provisions the default dashboards. Global, so it holds no tenant, and written only when the database is migrated. Its parameters, datasources and series are in the three tables that follow. A copy into a tenant carries the Guid of its template in VisualisationRegistry.DefaultTemplateGuid.';
```

## DefaultVisualisationRegistry indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistry_Guid" ON "DefaultVisualisationRegistry" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistry_Key" ON "DefaultVisualisationRegistry" USING btree ("Key");
```

## DefaultVisualisationRegistry relationships

These tables join to the DefaultVisualisationRegistry table:

```text
"DefaultVisualisationRegistryDatasource"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
"DefaultVisualisationRegistryParameter"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryParameter" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
```

The diagram of the DefaultVisualisationRegistry table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultVisualisationRegistry["DefaultVisualisationRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultVisualisationRegistryDatasource["DefaultVisualisationRegistryDatasource (not readable by dynamic SQL)"] {
        int DefaultVisualisationRegistryId FK
    }
    DefaultVisualisationRegistryParameter["DefaultVisualisationRegistryParameter (not readable by dynamic SQL)"] {
        int DefaultVisualisationRegistryId FK
    }
    DefaultVisualisationRegistryDatasource }o--|| DefaultVisualisationRegistry : "DefaultVisualisationRegistryId = Id, declared, not readable by dynamic SQL"
    DefaultVisualisationRegistryParameter }o--|| DefaultVisualisationRegistry : "DefaultVisualisationRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultVisualisationRegistry", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryParameter". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultVisualisationRegistry code

The DefaultVisualisationRegistry table is mapped by the class `Jube.Data.Poco.DefaultVisualisationRegistry` in `Jube.Data/Poco/DefaultVisualisationRegistry.cs`.
