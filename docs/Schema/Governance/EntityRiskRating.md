---
layout: default
title: EntityRiskRating
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityRiskRating

The risk rating of an entity key (for example an account or customer id), as supplied by the institution or set by hand. Append only: each change is a new version and the highest version is the current rating, so the rating history is the table itself.

The EntityRiskRating table is in the Governance area of the database schema and has 12 columns.

Dynamic SQL may not read the EntityRiskRating table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityRiskRating columns

```sql
CREATE TABLE "EntityRiskRating" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the rating belongs to.
    "KeyName" character varying(128) NOT NULL,
    -- The name of the key field the rating is about, for example Account.
    "KeyValue" character varying(256) NOT NULL,
    -- The value of the key exactly as it is stored against transactions and cases, so ciphertext for an encrypted key.
    "Version" integer NOT NULL,
    -- Starts at 1 and rises by one with each change; the highest version is current.
    "TierId" smallint NOT NULL,
    -- Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High.
    "Score" double precision,
    -- Optional numeric score the institution supplied alongside the tier.
    "SourceId" smallint NOT NULL,
    -- Enumeration (EntityRiskSource): 1 Imported from the institution, 2 Set by hand.
    "Reason" character varying(500),
    -- Why the rating was set; required when set by hand.
    "ReviewByDate" timestamp without time zone,
    -- When the rating is next due a review; a rating past this date is reported as due.
    "CreatedUser" text NOT NULL,
    "CreatedDate" timestamp without time zone NOT NULL,
    CONSTRAINT "PK_EntityRiskRating" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityRiskRating" IS 'The risk rating of an entity key (for example an account or customer id), as supplied by the institution or set by hand. Append only: each change is a new version and the highest version is the current rating, so the rating history is the table itself.';
```

## EntityRiskRating indexes

```sql
CREATE INDEX "IX_EntityRiskRating_ReviewByDate" ON "EntityRiskRating" USING btree ("ReviewByDate") WHERE "ReviewByDate" IS NOT NULL;
CREATE UNIQUE INDEX "IX_EntityRiskRating_Version" ON "EntityRiskRating" USING btree ("TenantRegistryId", "KeyName", "KeyValue", "Version");
```

## EntityRiskRating relationships

The EntityRiskRating table joins to these tables:

```text
"EntityRiskRating"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRating" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityRiskRating table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityRiskRating["EntityRiskRating (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityRiskRating }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityRiskRating", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityRiskRating code

The EntityRiskRating table is mapped by the class `Jube.Data.Poco.EntityRiskRating` in `Jube.Data/Poco/EntityRiskRating.cs`.
