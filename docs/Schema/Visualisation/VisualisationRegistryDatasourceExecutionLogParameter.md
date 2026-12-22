---
layout: default
title: VisualisationRegistryDatasourceExecutionLogParameter
parent: Visualisation Tables
grand_parent: Database Schema
generated: schema-constitution
---

# VisualisationRegistryDatasourceExecutionLogParameter

The parameter values one dashboard tile execution was given.

The VisualisationRegistryDatasourceExecutionLogParameter table is in the Visualisation area of the database schema and has 4 columns.

Dynamic SQL may read the VisualisationRegistryDatasourceExecutionLogParameter table.

## VisualisationRegistryDatasourceExecutionLogParameter columns

```sql
CREATE TABLE "VisualisationRegistryDatasourceExecutionLogParameter" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Value" text,
    "VisualisationRegistryDatasourceExecutionLogId" integer,
    "VisualisationRegistryParameterId" integer,
    CONSTRAINT "PK_VisualisationRegistryDatasourceExecutionLogParameter" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_VisualisationRegistryDatasourceExecutionLogParameter_Visuali" FOREIGN KEY ("VisualisationRegistryParameterId") REFERENCES "VisualisationRegistryParameter" ("Id")
);
COMMENT ON TABLE "VisualisationRegistryDatasourceExecutionLogParameter" IS 'The parameter values one dashboard tile execution was given.';
```

## VisualisationRegistryDatasourceExecutionLogParameter indexes

```sql
CREATE INDEX "IX_Truncated_VRDELP_VRDELI" ON "VisualisationRegistryDatasourceExecutionLogParameter" USING btree ("VisualisationRegistryDatasourceExecutionLogId");
CREATE INDEX "IX_VisualisationRegistryDatasourceExecutionLogParameter_Visuali" ON "VisualisationRegistryDatasourceExecutionLogParameter" USING btree ("VisualisationRegistryParameterId");
```

## VisualisationRegistryDatasourceExecutionLogParameter relationships

The VisualisationRegistryDatasourceExecutionLogParameter table joins to these tables:

```text
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryDatasourceExecutionLogId" = "VisualisationRegistryDatasourceExecutionLog"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
```

The diagram of the VisualisationRegistryDatasourceExecutionLogParameter table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    VisualisationRegistryDatasourceExecutionLog {
        int Id PK
    }
    VisualisationRegistryDatasourceExecutionLogParameter {
        int Id PK
        int VisualisationRegistryDatasourceExecutionLogId
        int VisualisationRegistryParameterId FK
    }
    VisualisationRegistryParameter {
        int Id PK
    }
    VisualisationRegistryDatasourceExecutionLogParameter }o..o| VisualisationRegistryDatasourceExecutionLog : "VisualisationRegistryDatasourceExecutionLogId = Id, by name"
    VisualisationRegistryDatasourceExecutionLogParameter }o--o| VisualisationRegistryParameter : "VisualisationRegistryParameterId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## VisualisationRegistryDatasourceExecutionLogParameter code

The VisualisationRegistryDatasourceExecutionLogParameter table is mapped by the class `Jube.Data.Poco.VisualisationRegistryDatasourceExecutionLogParameter` in `Jube.Data/Poco/VisualisationRegistryDatasourceExecutionLogParameter.cs`.
