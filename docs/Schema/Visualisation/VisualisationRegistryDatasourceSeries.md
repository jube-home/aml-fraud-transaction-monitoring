---
layout: default
title: VisualisationRegistryDatasourceSeries
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryDatasourceSeries

A named, typed series a dashboard tile's query is expected to return, which is what the chart binds to.

The VisualisationRegistryDatasourceSeries table is in the Visualisation area of the database schema and has 11 columns.

Dynamic SQL may read the VisualisationRegistryDatasourceSeries table.

## VisualisationRegistryDatasourceSeries columns

```sql
CREATE TABLE "VisualisationRegistryDatasourceSeries" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "VisualisationRegistryDatasourceId" integer,
    "Name" text,
    "DataTypeId" integer,
    "Ordinal" integer DEFAULT (0) NOT NULL,
    -- Position of the column in the SELECT list of the Datasource Command, counting from 1. Charts take their series from the columns in this order. Rebuilt every time the Datasource is saved. Rows written before this column existed were numbered by Id.
    "RoleId" integer,
    -- The chart role this column has been explicitly assigned to, an enumeration id from DatasourceChartRole: 1=Category, 2=Value, 3=Series, 4=X, 5=Y, 6=Size, 7=Open, 8=High, 9=Low, 10=Close, 11=Minimum, 12=FirstQuartile, 13=Median, 14=ThirdQuartile, 15=Maximum, 16=Latitude, 17=Longitude, 18=Country, 19=Label, 20=Parent, 21=Start, 22=End, 23=Target, 24=Row, 25=Column, 26=Line, 27=SecondaryLine. NULL means the column has no explicit role: when the chart is drawn it is assigned a role by position, so most columns of most Datasources are NULL. A column holds at most one role.
    "RoleOrder" integer,
    -- Order among the columns assigned to the same RoleId, counting from 1, for roles that take several columns such as Value, where each column is drawn as its own series. NULL when RoleId is NULL.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    "GridHidden" smallint,
    -- Whether this column is left out of the grid of the Datasource: NULL or 0 shown, 1 hidden. Set per column by the In grid switch of the Datasource builder and rebuilt with the other series rows every time the Datasource is saved. A hidden column is still returned by the Command and still drawn by the chart; it is only left out of the grid, on the server, so its values never reach the browser in the grid. The grid shows its columns in the order of the SELECT list, never in an order of its own. Has no effect when IncludeGrid on VisualisationRegistryDatasource is off.
    CONSTRAINT "PK_VisualisationRegistryDatasourceSeries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistryDatasourceSeries_VisualisationRegistryD" FOREIGN KEY ("VisualisationRegistryDatasourceId") REFERENCES "VisualisationRegistryDatasource" ("Id")
);
COMMENT ON TABLE "VisualisationRegistryDatasourceSeries" IS 'A named, typed series a dashboard tile''s query is expected to return, which is what the chart binds to.';
```

## VisualisationRegistryDatasourceSeries indexes

```sql
CREATE INDEX "IX_VisualisationRegistryDatasourceSeries_VisualisationRegistryD" ON "VisualisationRegistryDatasourceSeries" USING btree ("VisualisationRegistryDatasourceId");
```

## VisualisationRegistryDatasourceSeries relationships

The VisualisationRegistryDatasourceSeries table joins to these tables:

```text
"VisualisationRegistryDatasourceSeries"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryDatasourceSeries table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    VisualisationRegistryDatasource {
        int Id PK
    }
    VisualisationRegistryDatasourceSeries {
        int Id PK
        int VisualisationRegistryDatasourceId FK
    }
    VisualisationRegistryDatasourceSeries }o--o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryDatasourceSeries code

The VisualisationRegistryDatasourceSeries table is mapped by the class `Jube.Data.Poco.VisualisationRegistryDatasourceSeries` in `Jube.Data/Poco/VisualisationRegistryDatasourceSeries.cs`.
