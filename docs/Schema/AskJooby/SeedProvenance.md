---
layout: default
title: SeedProvenance
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# SeedProvenance

The record of what each seed did on this database, written by the seed itself in the same transaction. A seed is a migration or a boot-time seeder that places demonstration content on the example model, or on the demonstration copy of it when a person has changed the example model. One row per row a seed inserted or owns, holding the content it left so a later seed can tell whether a person has changed it since; and one row per seed (table name SeedUnit) saying where that seed went. A superseded row is logically deleted, never removed. This is bookkeeping about configuration and holds no data about a data subject.

The SeedProvenance table is in the Ask Jooby area of the database schema and has 16 columns.

Dynamic SQL may not read the SeedProvenance table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## SeedProvenance columns

```sql
CREATE TABLE "SeedProvenance" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer,
    -- The tenant the seed resolved: the tenant of the live example model, else the landlord tenant, else the lowest live tenant. Null when no tenant was live.
    "SeedKey" character varying(200) NOT NULL,
    -- Which seed wrote the row: jube-seed:Seed:<migration or seeder name>, or one of jube-seed:Baseline (rows of the example model as first shipped), jube-seed:DemonstrationCopy (rows of the demonstration copy) and jube-seed:Target (the one decision for this database).
    "TableName" character varying(100) NOT NULL,
    -- The table of the row this record describes, or SeedUnit for the one row per seed.
    "RowGuid" uuid,
    -- The Guid of the row this record describes. For a SeedUnit row, the md5 of the seed key as a Guid.
    "ContentHash" character varying(32),
    -- md5 of the Content text. Equal to the hash of the row's meaningful columns when the row is still as the seed left it.
    "Content" jsonb,
    -- The row's meaningful columns as the seed left them: everything except ids, Guids, tenant, version, deleted and audit columns, and the engine counters. A row is still as seeded when every column recorded here and still present holds the recorded value.
    "TargetId" smallint NOT NULL,
    -- Where the seed went: 1 the example model (or, for a seed that hangs off the tenant, the resolved tenant), 2 the demonstration copy, which is used when a person has changed the example model, 3 not applied, in which case Reason says why.
    "Reason" character varying(1000),
    -- Why the target is 2 or 3, in words. Empty when the seed went to the example model.
    "CreatedDate" timestamp without time zone,
    -- When the seed recorded the row.
    "CreatedUser" character varying(255),
    -- Always Administrator: seeds run as the platform.
    "UpdatedDate" timestamp without time zone,
    -- When a seed last refreshed the recorded content.
    "UpdatedUser" character varying(255),
    -- Always Administrator: seeds run as the platform.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 1 when the record has been superseded. Rows are never removed because the application role has no DELETE.
    "DeletedDate" timestamp without time zone,
    -- When the record was superseded.
    "DeletedUser" character varying(255),
    -- Who superseded the record.
    CONSTRAINT "PK_SeedProvenance" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "SeedProvenance" IS 'The record of what each seed did on this database, written by the seed itself in the same transaction. A seed is a migration or a boot-time seeder that places demonstration content on the example model, or on the demonstration copy of it when a person has changed the example model. One row per row a seed inserted or owns, holding the content it left so a later seed can tell whether a person has changed it since; and one row per seed (table name SeedUnit) saying where that seed went. A superseded row is logically deleted, never removed. This is bookkeeping about configuration and holds no data about a data subject.';
```

## SeedProvenance indexes

```sql
CREATE INDEX "IX_SeedProvenance_SeedKey" ON "SeedProvenance" USING btree ("SeedKey");
CREATE UNIQUE INDEX "UX_SeedProvenance_TableName_RowGuid" ON "SeedProvenance" USING btree ("TableName", "RowGuid") WHERE "Deleted" = 0;
```

## SeedProvenance relationships

The SeedProvenance table joins to these tables:

```text
"SeedProvenance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "SeedProvenance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the SeedProvenance table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    SeedProvenance["SeedProvenance (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    SeedProvenance }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SeedProvenance", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## SeedProvenance code

The SeedProvenance table is mapped by the class `Jube.Data.Poco.SeedProvenance` in `Jube.Data/Poco/SeedProvenance.cs`.
