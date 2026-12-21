---
layout: default
title: AdvancedAnalyticsCache
parent: Advanced Analytics Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AdvancedAnalyticsCache

Packed datasets the Advanced Analytics tooling has materialised and may reuse, addressed by Guid and expiring at ExpiryDate. Data holds the packed rows rather than readable values, so read Rows, Columns and SizeBytes for shape and go to the owning run for meaning.

The AdvancedAnalyticsCache table is in the Advanced Analytics area of the database schema and has 14 columns.

Dynamic SQL may read the AdvancedAnalyticsCache table.

## AdvancedAnalyticsCache columns

```sql
CREATE TABLE "AdvancedAnalyticsCache" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "Data" bytea NOT NULL,
    "Rows" integer NOT NULL,
    "Columns" integer NOT NULL,
    "PackingVersion" integer NOT NULL,
    "SizeBytes" bigint NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    "CreatedUser" text,
    "ExpiryDate" timestamp without time zone NOT NULL,
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user or process that swept it.
    CONSTRAINT "PK_AdvancedAnalyticsCache" PRIMARY KEY ("Id"),
    CONSTRAINT "UQ_AdvancedAnalyticsCache_Guid" UNIQUE ("Guid"),
    CONSTRAINT "FK_AdvancedAnalyticsCache_TenantRegistry" FOREIGN KEY ("TenantRegistryId") REFERENCES "TenantRegistry" ("Id")
);
COMMENT ON TABLE "AdvancedAnalyticsCache" IS 'Packed datasets the Advanced Analytics tooling has materialised and may reuse, addressed by Guid and expiring at ExpiryDate. Data holds the packed rows rather than readable values, so read Rows, Columns and SizeBytes for shape and go to the owning run for meaning.';
```

## AdvancedAnalyticsCache indexes

```sql
CREATE INDEX "IX_AdvancedAnalyticsCache_ExpiryDate" ON "AdvancedAnalyticsCache" USING btree ("ExpiryDate");
CREATE INDEX "IX_AdvancedAnalyticsCache_ExpiryDate_Live" ON "AdvancedAnalyticsCache" USING btree ("ExpiryDate") WHERE "Deleted" = 0;
CREATE INDEX "IX_AdvancedAnalyticsCache_Tenant" ON "AdvancedAnalyticsCache" USING btree ("TenantRegistryId");
```

## AdvancedAnalyticsCache relationships

The AdvancedAnalyticsCache table joins to these tables:

```text
"AdvancedAnalyticsCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AdvancedAnalyticsCache table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AdvancedAnalyticsCache {
        bigint Id PK
        int TenantRegistryId FK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AdvancedAnalyticsCache }o--|| TenantRegistry : "TenantRegistryId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AdvancedAnalyticsCache code

The AdvancedAnalyticsCache table is mapped by the class `Jube.Data.Poco.AdvancedAnalyticsCache` in `Jube.Data/Poco/AdvancedAnalyticsCache.cs`.
