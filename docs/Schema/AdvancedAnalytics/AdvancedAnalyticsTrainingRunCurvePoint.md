---
layout: default
title: AdvancedAnalyticsTrainingRunCurvePoint
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRunCurvePoint

Points of an evaluation curve produced by a training run, such as a receiver operating characteristic, identified by Curve and Split and ordered by PointIndex. One row per plotted point.

The AdvancedAnalyticsTrainingRunCurvePoint table is in the Advanced Analytics area of the database schema and has 10 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRunCurvePoint table.

## AdvancedAnalyticsTrainingRunCurvePoint columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRunCurvePoint" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "AdvancedAnalyticsTrainingRunId" integer NOT NULL,
    "Curve" integer NOT NULL,
    "Split" integer NOT NULL,
    "PointIndex" integer NOT NULL,
    "X" double precision,
    "Y" double precision,
    "Threshold" double precision,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRunCurvePoint" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunCurvePoint_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunCurvePoint_Run" FOREIGN KEY ("AdvancedAnalyticsTrainingRunId") REFERENCES "AdvancedAnalyticsTrainingRun" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsRunCurvePoint_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRunCurvePoint" IS 'Points of an evaluation curve produced by a training run, such as a receiver operating characteristic, identified by Curve and Split and ordered by PointIndex. One row per plotted point.';
```

## AdvancedAnalyticsTrainingRunCurvePoint indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsRunCurvePoint_Instance" ON "AdvancedAnalyticsTrainingRunCurvePoint" USING btree ("AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsRunCurvePoint_Tenant_Run" ON "AdvancedAnalyticsTrainingRunCurvePoint" USING btree ("TenantRegistryId", "AdvancedAnalyticsTrainingRunId");
```

## AdvancedAnalyticsTrainingRunCurvePoint relationships

The AdvancedAnalyticsTrainingRunCurvePoint table joins to these tables:

```text
"AdvancedAnalyticsTrainingRunCurvePoint"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsTrainingRunCurvePoint table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunCurvePoint {
        bigint Id PK
        int TenantRegistryId FK
        int AskJoobyAnalyticsInstanceId FK
        int AdvancedAnalyticsTrainingRunId FK
    }
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsTrainingRunCurvePoint code

The AdvancedAnalyticsTrainingRunCurvePoint table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRunCurvePoint` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRunCurvePoint.cs`.
