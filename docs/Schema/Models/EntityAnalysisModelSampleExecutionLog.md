---
layout: default
title: EntityAnalysisModelSampleExecutionLog
parent: Models Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityAnalysisModelSampleExecutionLog

One run of the model sampling query over the archive, with the range it covered, how long it took and the error if it failed.

The EntityAnalysisModelSampleExecutionLog table is in the Models area of the database schema and has 11 columns.

Dynamic SQL may read the EntityAnalysisModelSampleExecutionLog table.

## EntityAnalysisModelSampleExecutionLog columns

```sql
CREATE TABLE "EntityAnalysisModelSampleExecutionLog" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EntityAnalysisModelId" integer,
    "DateFrom" timestamp without time zone,
    "DateTo" timestamp without time zone,
    "Sample" double precision,
    "InError" smallint,
    "ErrorStack" text,
    "RowCount" integer,
    "ResponseTime" bigint,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" text,
    CONSTRAINT "PK_EntityAnalysisModelSampleExecutionLog" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EntityAnalysisModelSampleExecutionLog_EntityAnalysisModelId_" FOREIGN KEY ("EntityAnalysisModelId") REFERENCES "EntityAnalysisModel" ("Id")
);
COMMENT ON TABLE "EntityAnalysisModelSampleExecutionLog" IS 'One run of the model sampling query over the archive, with the range it covered, how long it took and the error if it failed.';
```

## EntityAnalysisModelSampleExecutionLog indexes

```sql
CREATE INDEX "IX_EntityAnalysisModelSampleExecutionLog_CreatedDate" ON "EntityAnalysisModelSampleExecutionLog" USING btree ("CreatedDate");
CREATE INDEX "IX_EntityAnalysisModelSampleExecutionLog_EntityAnalysisModelId" ON "EntityAnalysisModelSampleExecutionLog" USING btree ("EntityAnalysisModelId");
```

## EntityAnalysisModelSampleExecutionLog relationships

The EntityAnalysisModelSampleExecutionLog table joins to these tables:

```text
"EntityAnalysisModelSampleExecutionLog"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
```

The diagram of the EntityAnalysisModelSampleExecutionLog table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityAnalysisModel {
        int Id PK
    }
    EntityAnalysisModelSampleExecutionLog {
        bigint Id PK
        int EntityAnalysisModelId FK
    }
    EntityAnalysisModelSampleExecutionLog }o--o| EntityAnalysisModel : "EntityAnalysisModelId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## EntityAnalysisModelSampleExecutionLog code

The EntityAnalysisModelSampleExecutionLog table is mapped by the class `Jube.Data.Poco.EntityAnalysisModelSampleExecutionLog` in `Jube.Data/Poco/EntityAnalysisModelSampleExecutionLog.cs`.
