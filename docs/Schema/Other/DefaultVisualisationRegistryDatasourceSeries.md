---
layout: default
title: DefaultVisualisationRegistryDatasourceSeries
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultVisualisationRegistryDatasourceSeries

A named, typed column a template tile is expected to return and the chart role it takes, copied into VisualisationRegistryDatasourceSeries. Global, written only when the database is migrated. Has no Guid because the table it is copied into has none.

The DefaultVisualisationRegistryDatasourceSeries table is in the Other area of the database schema and has 13 columns.

Dynamic SQL may not read the DefaultVisualisationRegistryDatasourceSeries table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultVisualisationRegistryDatasourceSeries columns

```sql
CREATE TABLE "DefaultVisualisationRegistryDatasourceSeries" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "DefaultVisualisationRegistryDatasourceId" integer NOT NULL,
    -- The template tile the column belongs to.
    "Name" text NOT NULL,
    -- The column name, which is the alias in the SELECT list of the tile. Never localised.
    "DataTypeId" integer NOT NULL,
    -- The data type of the column. See VisualisationRegistryDatasourceSeries.DataTypeId.
    "Ordinal" integer NOT NULL,
    -- Position of the column in the SELECT list, counting from 1.
    "RoleId" integer,
    -- The chart role the column is explicitly assigned to, or null. See VisualisationRegistryDatasourceSeries.RoleId.
    "RoleOrder" integer,
    -- Order among the columns of the same role, or null when RoleId is null.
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
    "GridHidden" smallint,
    -- 1 when the column is left out of the grid of the template tile, NULL or 0 when it is shown. Copied into VisualisationRegistryDatasourceSeries.GridHidden; see that column.
    CONSTRAINT "PK_DefaultVisualisationRegistryDatasourceSeries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultVisualisationRegistryDatasourceSeries_DefaultVisualis" FOREIGN KEY ("DefaultVisualisationRegistryDatasourceId") REFERENCES "DefaultVisualisationRegistryDatasource" ("Id")
);
COMMENT ON TABLE "DefaultVisualisationRegistryDatasourceSeries" IS 'A named, typed column a template tile is expected to return and the chart role it takes, copied into VisualisationRegistryDatasourceSeries. Global, written only when the database is migrated. Has no Guid because the table it is copied into has none.';
```

## DefaultVisualisationRegistryDatasourceSeries indexes

```sql
CREATE INDEX "IX_DefaultVisualisationRegistryDatasourceSeries_DatasourceId" ON "DefaultVisualisationRegistryDatasourceSeries" USING btree ("DefaultVisualisationRegistryDatasourceId");
```

## DefaultVisualisationRegistryDatasourceSeries relationships

The DefaultVisualisationRegistryDatasourceSeries table joins to these tables:

```text
"DefaultVisualisationRegistryDatasourceSeries"."DefaultVisualisationRegistryDatasourceId" = "DefaultVisualisationRegistryDatasource"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasourceSeries" not readable by dynamic SQL, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL)
```

The diagram of the DefaultVisualisationRegistryDatasourceSeries table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultVisualisationRegistryDatasource["DefaultVisualisationRegistryDatasource (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultVisualisationRegistryDatasourceSeries["DefaultVisualisationRegistryDatasourceSeries (not readable by dynamic SQL)"] {
        int Id PK
        int DefaultVisualisationRegistryDatasourceId FK
    }
    DefaultVisualisationRegistryDatasourceSeries }o--|| DefaultVisualisationRegistryDatasource : "DefaultVisualisationRegistryDatasourceId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultVisualisationRegistryDatasourceSeries code

The DefaultVisualisationRegistryDatasourceSeries table is mapped by the class `Jube.Data.Poco.DefaultVisualisationRegistryDatasourceSeries` in `Jube.Data/Poco/DefaultVisualisationRegistryDatasourceSeries.cs`.
