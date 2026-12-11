---
layout: default
title: VisualisationRegistryDatasourceExecutionLog
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryDatasourceExecutionLog

One execution of a dashboard tile's query, with how long it took and how many records it returned.

The VisualisationRegistryDatasourceExecutionLog table is in the Visualisation area of the database schema and has 7 columns.

Dynamic SQL may read the VisualisationRegistryDatasourceExecutionLog table.

## VisualisationRegistryDatasourceExecutionLog columns

```sql
CREATE TABLE "VisualisationRegistryDatasourceExecutionLog" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Error" text,
    "Records" integer,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    "ResponseTime" integer,
    "VisualisationRegistryDatasourceId" integer,
    CONSTRAINT "PK_VisualisationRegistryDatasourceExecutionLog" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "VisualisationRegistryDatasourceExecutionLog" IS 'One execution of a dashboard tile''s query, with how long it took and how many records it returned.';
```

## VisualisationRegistryDatasourceExecutionLog indexes

```sql
CREATE INDEX "IX_VisualisationRegistryDatasourceExecutionLog_CreatedDate" ON "VisualisationRegistryDatasourceExecutionLog" USING btree ("CreatedDate");
CREATE INDEX "IX_VisualisationRegistryDatasourceExecutionLog_VisualisationReg" ON "VisualisationRegistryDatasourceExecutionLog" USING btree ("VisualisationRegistryDatasourceId");
```

## VisualisationRegistryDatasourceExecutionLog relationships

The VisualisationRegistryDatasourceExecutionLog table joins to these tables:

```text
"VisualisationRegistryDatasourceExecutionLog"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (by name, many to zero or one)
```

These tables join to the VisualisationRegistryDatasourceExecutionLog table:

```text
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryDatasourceExecutionLogId" = "VisualisationRegistryDatasourceExecutionLog"."Id" (by name, many to zero or one)
```

The diagram of the VisualisationRegistryDatasourceExecutionLog table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    VisualisationRegistryDatasource {
        int Id PK
    }
    VisualisationRegistryDatasourceExecutionLog {
        int Id PK
        int VisualisationRegistryDatasourceId
    }
    VisualisationRegistryDatasourceExecutionLogParameter {
        int VisualisationRegistryDatasourceExecutionLogId
    }
    VisualisationRegistryDatasourceExecutionLog }o..o| VisualisationRegistryDatasource : "VisualisationRegistryDatasourceId = Id, by name"
    VisualisationRegistryDatasourceExecutionLogParameter }o..o| VisualisationRegistryDatasourceExecutionLog : "VisualisationRegistryDatasourceExecutionLogId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryDatasourceExecutionLog code

The VisualisationRegistryDatasourceExecutionLog table is mapped by the class `Jube.Data.Poco.VisualisationRegistryDatasourceExecutionLog` in `Jube.Data/Poco/VisualisationRegistryDatasourceExecutionLog.cs`.
