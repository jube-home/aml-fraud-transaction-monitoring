---
layout: default
title: AskJoobyAnalyticsTrainedModel
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAnalyticsTrainedModel

A trained Advanced Analytics model, of the kind named in Kind, belonging to one AskJoobyAnalyticsInstance. The row itself is the identity and the pointer to whichever version is live in ActiveVersionId; the fitted parameters are in AskJoobyAnalyticsTrainedModelVersion.

The AskJoobyAnalyticsTrainedModel table is in the Ask Jooby area of the database schema and has 17 columns.

Dynamic SQL may read the AskJoobyAnalyticsTrainedModel table.

## AskJoobyAnalyticsTrainedModel columns

```sql
CREATE TABLE "AskJoobyAnalyticsTrainedModel" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "AskJoobyAnalyticsInstanceId" integer NOT NULL,
    "Name" text NOT NULL,
    "KindId" integer NOT NULL,
    "Active" smallint DEFAULT (0) NOT NULL,
    -- Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of "Deleted" -- an active row can still be deleted, and a live row can be inactive.
    "ActiveVersionId" integer,
    "SourceId" integer NOT NULL,
    "CorrelationKey" text,
    "CreatedDate" timestamp without time zone NOT NULL,
    "CreatedUser" text,
    "UpdatedDate" timestamp without time zone,
    "Version" integer DEFAULT (1) NOT NULL,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test ("Deleted" = 0 OR "Deleted" IS NULL) for live rows; testing "Deleted" = 0 alone silently returns nothing on live data.
    "DeletedDate" timestamp without time zone,
    "DeletedUser" text,
    CONSTRAINT "PK_AskJoobyAnalyticsTrainedModel" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_AskJoobyAnalyticsTrainedModel_Guid" UNIQUE ("Guid"),
    CONSTRAINT "FK_AskJoobyAnalyticsTrainedModel_Instance" FOREIGN KEY ("AskJoobyAnalyticsInstanceId") REFERENCES "AskJoobyAnalyticsInstance" ("Id"),
    CONSTRAINT "FK_AskJoobyAnalyticsTrainedModel_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AskJoobyAnalyticsTrainedModel" IS 'A trained Advanced Analytics model, of the kind named in Kind, belonging to one AskJoobyAnalyticsInstance. The row itself is the identity and the pointer to whichever version is live in ActiveVersionId; the fitted parameters are in AskJoobyAnalyticsTrainedModelVersion.';
```

## AskJoobyAnalyticsTrainedModel indexes

```sql
CREATE INDEX "IX_AskJoobyAnalyticsTrainedModel_Tenant_Correlation" ON "AskJoobyAnalyticsTrainedModel" USING btree ("TenantRegistryId", "CorrelationKey");
CREATE INDEX "IX_AskJoobyAnalyticsTrainedModel_Tenant_Instance" ON "AskJoobyAnalyticsTrainedModel" USING btree ("TenantRegistryId", "AskJoobyAnalyticsInstanceId");
```

## AskJoobyAnalyticsTrainedModel relationships

The AskJoobyAnalyticsTrainedModel table joins to these tables:

```text
"AskJoobyAnalyticsTrainedModel"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AskJoobyAnalyticsTrainedModel"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyAnalyticsTrainedModel table:

```text
"AskJoobyAnalyticsTrainedModelVersion"."AskJoobyAnalyticsTrainedModelId" = "AskJoobyAnalyticsTrainedModel"."Id" (declared, many to one)
```

The diagram of the AskJoobyAnalyticsTrainedModel table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyAnalyticsInstance {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModel {
        int Id PK
        int TenantRegistryId FK
        int AskJoobyAnalyticsInstanceId FK
    }
    AskJoobyAnalyticsTrainedModelVersion {
        int AskJoobyAnalyticsTrainedModelId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyAnalyticsTrainedModel }o--|| AskJoobyAnalyticsInstance : "AskJoobyAnalyticsInstanceId = Id, declared"
    AskJoobyAnalyticsTrainedModel }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModelVersion }o--|| AskJoobyAnalyticsTrainedModel : "AskJoobyAnalyticsTrainedModelId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyAnalyticsTrainedModel code

The AskJoobyAnalyticsTrainedModel table is mapped by the class `Jube.Data.Poco.AskJoobyAnalyticsTrainedModel` in `Jube.Data/Poco/AskJoobyAnalyticsTrainedModel.cs`.
