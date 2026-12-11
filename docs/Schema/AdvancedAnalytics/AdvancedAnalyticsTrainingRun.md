---
layout: default
title: AdvancedAnalyticsTrainingRun
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsTrainingRun

One execution of Advanced Analytics training, claimed by a server and heartbeating while it works. Arguments and InputPointer say what it was asked to do and where its data came from, Status and Progress say how far it got, and Error says why it stopped if it did.

The AdvancedAnalyticsTrainingRun table is in the Advanced Analytics area of the database schema and has 25 columns.

Dynamic SQL may read the AdvancedAnalyticsTrainingRun table.

## AdvancedAnalyticsTrainingRun columns

```sql
CREATE TABLE "AdvancedAnalyticsTrainingRun" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "UserName" text,
    "KindId" integer NOT NULL,
    "JobMode" integer NOT NULL,
    "StatusId" integer NOT NULL,
    "Arguments" jsonb,
    "InputPointer" uuid,
    "Seed" bigint,
    "Progress" double precision DEFAULT (0) NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "StartedDate" timestamp without time zone,
    "CompletedDate" timestamp without time zone,
    "UpdatedDate" timestamp without time zone,
    "Error" text,
    "CreatedUser" text,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    "ModelKindId" smallint,
    "HeartbeatDate" timestamp without time zone,
    "ClaimedBy" text,
    "ClaimedDate" timestamp without time zone,
    CONSTRAINT "PK_AdvancedAnalyticsTrainingRun" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_AdvancedAnalyticsTrainingRun_Guid" UNIQUE ("Guid"),
    CONSTRAINT "FK_AdvancedAnalyticsTrainingRun_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AdvancedAnalyticsTrainingRun_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsTrainingRun" IS 'One execution of Advanced Analytics training, claimed by a server and heartbeating while it works. Arguments and InputPointer say what it was asked to do and where its data came from, Status and Progress say how far it got, and Error says why it stopped if it did.';
```

## AdvancedAnalyticsTrainingRun indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsTrainingRun_Active" ON "AdvancedAnalyticsTrainingRun" USING btree ("TenantRegistryId", "HeartbeatDate") WHERE "StatusId" IN (2, 5) AND "Deleted" = 0;
CREATE INDEX "IX_AdvancedAnalyticsTrainingRun_Pending" ON "AdvancedAnalyticsTrainingRun" USING btree ("CreatedDate", "Id") WHERE "StatusId" = 1 AND "Deleted" = 0;
CREATE INDEX "IX_AdvancedAnalyticsTrainingRun_Tenant_Instance" ON "AdvancedAnalyticsTrainingRun" USING btree ("TenantRegistryId", "AskJoobyAnalyticsInstanceId");
CREATE INDEX "IX_AdvancedAnalyticsTrainingRun_Tenant_Started" ON "AdvancedAnalyticsTrainingRun" USING btree ("TenantRegistryId", "StartedDate" DESC);
CREATE INDEX "IX_AdvancedAnalyticsTrainingRun_Tenant_Status" ON "AdvancedAnalyticsTrainingRun" USING btree ("TenantRegistryId", "StatusId");
```

## AdvancedAnalyticsTrainingRun relationships

The AdvancedAnalyticsTrainingRun table joins to these tables:

```text
"AdvancedAnalyticsTrainingRun"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRun"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AdvancedAnalyticsTrainingRun table:

```text
"AdvancedAnalyticsTrainingRunCurvePoint"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModelVersion"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to zero or one)
```

The diagram of the AdvancedAnalyticsTrainingRun table shows it with 8 of the 9 tables it is directly related to, those joined by a declared foreign key first and then in name order. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsTrainingRun {
        int Id PK
        int AskJoobyAnalyticsInstanceId FK
    }
    AdvancedAnalyticsTrainingRunCurvePoint {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRunIteration {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRunMetric {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRunStep {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRunTrial {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRunVariable {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModelVersion {
        int AdvancedAnalyticsTrainingRunId FK
    }
    AdvancedAnalyticsTrainingRun }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunStep }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
    AskJoobyAnalyticsTrainedModelVersion }o--o| AdvancedAnalyticsTrainingRun : "AdvancedAnalyticsTrainingRunId = Id, declared"
```

The diagram does not draw the other 1 related table of the AdvancedAnalyticsTrainingRun table. Every one of them is in the join lists above.

Every entity in the diagram is named exactly as its table.

## AdvancedAnalyticsTrainingRun code

The AdvancedAnalyticsTrainingRun table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsTrainingRun` in `Jube.Data/Poco/AdvancedAnalyticsTrainingRun.cs`.
