---
layout: default
title: DefaultVisualisationRegistryDatasource
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultVisualisationRegistryDatasource

One tile of a template dashboard: the SQL it runs, how its result is drawn and where it sits in the grid, copied into VisualisationRegistryDatasource with the dashboard. Global, written only when the database is migrated.

The DefaultVisualisationRegistryDatasource table is in the Other area of the database schema and has 20 columns.

Dynamic SQL may not read the DefaultVisualisationRegistryDatasource table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultVisualisationRegistryDatasource columns

```sql
CREATE TABLE "DefaultVisualisationRegistryDatasource" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install.
    "DefaultVisualisationRegistryId" integer NOT NULL,
    -- The template dashboard the tile belongs to.
    "Key" character varying(200) NOT NULL,
    -- A readable dotted path that begins with the Key of the template dashboard, such as Cases.Registers.OpenCasesByStatus.
    "Name" text NOT NULL,
    -- The English name of the tile the copy takes when no localised name applies. Unique within its dashboard.
    "Description" character varying(500),
    -- The English description of what the tile shows. Up to 500 characters.
    "Command" text NOT NULL,
    -- The SQL the tile runs. It reads only fixed platform tables and the engine written sections of the archived transaction, never the payload fields or configuration of a model.
    "Priority" integer DEFAULT (0) NOT NULL,
    -- The order of the tile on the dashboard when it has not been placed. See VisualisationRegistryDatasource.Priority.
    "IncludeGrid" smallint DEFAULT (0) NOT NULL,
    -- 1 when the result is also shown as a grid, 0 when only as the chart.
    "ColumnSpan" integer DEFAULT (1) NOT NULL,
    -- How many grid columns the tile spans.
    "RowSpan" integer DEFAULT (1) NOT NULL,
    -- How many grid rows the tile spans.
    "ColumnStart" integer,
    -- The 1-based grid column the tile starts in, or null when it flows into the first free cell.
    "RowStart" integer,
    -- The 1-based grid row the tile starts in, or null when it flows into the first free cell.
    "DisplayKindId" integer,
    -- Which chart the tile is drawn as. See VisualisationRegistryDatasource.DisplayKindId.
    "TemplateText" text,
    -- The template the tile is drawn from when DisplayKindId is 29. Text inside it is English and is not localised.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultVisualisationRegistryDatasource" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultVisualisationRegistryDatasource_DefaultVisualisationR" FOREIGN KEY ("DefaultVisualisationRegistryId") REFERENCES "DefaultVisualisationRegistry" ("Id")
);
COMMENT ON TABLE "DefaultVisualisationRegistryDatasource" IS 'One tile of a template dashboard: the SQL it runs, how its result is drawn and where it sits in the grid, copied into VisualisationRegistryDatasource with the dashboard. Global, written only when the database is migrated.';
```

## DefaultVisualisationRegistryDatasource indexes

```sql
CREATE INDEX "IX_DefaultVisualisationRegistryDatasource_RegistryId" ON "DefaultVisualisationRegistryDatasource" USING btree ("DefaultVisualisationRegistryId");
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistryDatasource_Guid" ON "DefaultVisualisationRegistryDatasource" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultVisualisationRegistryDatasource_Key" ON "DefaultVisualisationRegistryDatasource" USING btree ("Key");
```

## DefaultVisualisationRegistryDatasource relationships

The DefaultVisualisationRegistryDatasource table joins to these tables:

```text
"DefaultVisualisationRegistryDatasource"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
```

These tables join to the DefaultVisualisationRegistryDatasource table:

```text
"DefaultVisualisationRegistryDatasourceSeries"."DefaultVisualisationRegistryDatasourceId" = "DefaultVisualisationRegistryDatasource"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasourceSeries" not readable by dynamic SQL, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL)
```

The diagram of the DefaultVisualisationRegistryDatasource table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultVisualisationRegistry["DefaultVisualisationRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultVisualisationRegistryDatasource["DefaultVisualisationRegistryDatasource (not readable by dynamic SQL)"] {
        int Id PK
        int DefaultVisualisationRegistryId FK
    }
    DefaultVisualisationRegistryDatasourceSeries["DefaultVisualisationRegistryDatasourceSeries (not readable by dynamic SQL)"] {
        int DefaultVisualisationRegistryDatasourceId FK
    }
    DefaultVisualisationRegistryDatasource }o--|| DefaultVisualisationRegistry : "DefaultVisualisationRegistryId = Id, declared, not readable by dynamic SQL"
    DefaultVisualisationRegistryDatasourceSeries }o--|| DefaultVisualisationRegistryDatasource : "DefaultVisualisationRegistryDatasourceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultVisualisationRegistry", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultVisualisationRegistryDatasource code

The DefaultVisualisationRegistryDatasource table is mapped by the class `Jube.Data.Poco.DefaultVisualisationRegistryDatasource` in `Jube.Data/Poco/DefaultVisualisationRegistryDatasource.cs`.
