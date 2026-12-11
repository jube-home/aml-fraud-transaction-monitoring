---
layout: default
title: VisualisationRegistryDatasource
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryDatasource

One tile on a dashboard: the SQL it runs, how its result is rendered, and where it sits in the grid. VisualisationTypeId says whether the display is a chart, a map or HTML.

The VisualisationRegistryDatasource table is in the Visualisation area of the database schema and has 29 columns.

Dynamic SQL may read the VisualisationRegistryDatasource table.

## VisualisationRegistryDatasource columns

VisualisationRegistryDatasource: columns 1 to 15 of 29.

```sql
CREATE TABLE "VisualisationRegistryDatasource" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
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
    "Version" integer,
    "VisualisationTypeId" smallint
    -- How VisualisationText is rendered for this datasource. 1=Kendo chart built from the Javascript configuration in VisualisationText, 2=map Javascript, 3=HTML. Only validated when IncludeDisplay is set, so a datasource that feeds a grid rather than a display may hold 0.
);
COMMENT ON TABLE "VisualisationRegistryDatasource" IS 'One tile on a dashboard: the SQL it runs, how its result is rendered, and where it sits in the grid. VisualisationTypeId says whether the display is a chart, a map or HTML.';
```

VisualisationRegistryDatasource: columns 16 to 29 of 29.

```sql
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "Command" text;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "VisualisationText" text;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "Priority" integer;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "IncludeGrid" smallint;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "IncludeDisplay" smallint;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "ColumnSpan" integer;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "RowSpan" integer;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "Guid" uuid;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "ImportId" integer;
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "DisplayKindId" integer;
-- Which chart the Datasource is drawn as, an enumeration id from DatasourceDisplayKind: 1=Column, 2=Bar, 3=StackedColumn, 4=StackedBar, 5=PercentStackedColumn, 6=PercentStackedBar, 7=Line, 8=Area, 9=StackedArea, 10=PercentStackedArea, 11=Pie, 12=Donut, 13=Scatter, 14=Histogram, 15=Heatmap, 16=Combo, 17=BoxPlot, 18=Candlestick, 19=Waterfall, 20=Funnel, 21=Radar, 22=Polar, 23=Gauge, 24=Bullet, 25=Sparkline, 26=Treemap, 27=Gantt, 28=Map, 29=Template. NULL or 0 means no chart is drawn and the Datasource is shown as a grid only. The chart is drawn on the server as an SVG from the columns of the Command, each column filling a chart role by position unless the RoleId of a series row says otherwise. Replaces the legacy VisualisationTypeId and VisualisationText, which held a Kendo JavaScript literal.
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "TemplateText" text;
-- The template the Datasource is drawn from when DisplayKindId is 29 (Template): markup in a small Vue-style dialect, rendered on the server with every value escaped. NULL when unset or when the Datasource is drawn as another kind.
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "Description" character varying(500);
-- Optional free text the user enters to describe what this Visualisation Registry Datasource is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "ColumnStart" integer;
-- The 1-based dashboard grid column the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order, which is how every Datasource behaved before placement existed. Set when the dashboard is arranged on the canvas, and then the tile stays where it was put. On a screen too narrow for the grid the tiles are stacked by row, then column, then Priority.
ALTER TABLE "VisualisationRegistryDatasource" ADD COLUMN "RowStart" integer;
-- The 1-based dashboard grid row the tile starts in. NULL means the tile has not been placed and flows into the first free cell in Priority order. Set together with ColumnStart when the dashboard is arranged on the canvas.
```

VisualisationRegistryDatasource: constraints.

```sql
ALTER TABLE "VisualisationRegistryDatasource" ADD CONSTRAINT "PK_VisualisationRegistryDatasource" PRIMARY KEY ("Id");
ALTER TABLE "VisualisationRegistryDatasource" ADD CONSTRAINT "FK_VisualisationRegistryDatasource_ImportId_Import_Id" FOREIGN KEY ("ImportId") REFERENCES "Import" ("Id");
ALTER TABLE "VisualisationRegistryDatasource" ADD CONSTRAINT "FK_VisualisationRegistryDatasource_VisualisationRegistryId_Visu" FOREIGN KEY ("VisualisationRegistryId") REFERENCES "VisualisationRegistry" ("Id");
```

## VisualisationRegistryDatasource indexes

```sql
CREATE INDEX "IX_VisualisationRegistryDatasource_Guid" ON "VisualisationRegistryDatasource" USING btree ("Guid");
CREATE INDEX "IX_VisualisationRegistryDatasource_ImportId" ON "VisualisationRegistryDatasource" USING btree ("ImportId");
CREATE INDEX "IX_VisualisationRegistryDatasource_VisualisationRegistryId" ON "VisualisationRegistryDatasource" USING btree ("VisualisationRegistryId");
CREATE UNIQUE INDEX "UX_VisualisationRegistryDatasource_VisualisationRegistryId_Name" ON "VisualisationRegistryDatasource" USING btree ("VisualisationRegistryId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0;
```

## VisualisationRegistryDatasource relationships

The VisualisationRegistryDatasource table joins to these tables:

```text
"VisualisationRegistryDatasource"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasource"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
```

These tables join to the VisualisationRegistryDatasource table:

```text
"VisualisationRegistryDatasourceExecutionLog"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceSeries"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryDatasource table shows it with 5 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    VisualisationRegistry {
        int Id PK
    }
    VisualisationRegistryDatasource {
        int Id PK
        int VisualisationRegistryId FK
        int ImportId FK
    }
    VisualisationRegistryDatasourceExecutionLog {
        int VisualisationRegistryDatasourceId
    }
    VisualisationRegistryDatasourceSeries {
        int VisualisationRegistryDatasourceId FK
    }
    VisualisationRegistryDatasourceVersion {
        int VisualisationRegistryDatasourceId FK
    }
    VisualisationRegistryDatasource }o--o| Import : "ImportId = Id, declared"
    VisualisationRegistryDatasource }o--o| VisualisationRegistry : "VisualisationRegistryId = Id, declared"
    VisualisationRegistryDatasourceExecutionLog }o..o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, by name"
    VisualisationRegistryDatasourceSeries }o--o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, declared"
    VisualisationRegistryDatasourceVersion }o--o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryDatasource code

The VisualisationRegistryDatasource table is mapped by the class `Jube.Data.Poco.VisualisationRegistryDatasource` in `Jube.Data/Poco/VisualisationRegistryDatasource.cs`.
