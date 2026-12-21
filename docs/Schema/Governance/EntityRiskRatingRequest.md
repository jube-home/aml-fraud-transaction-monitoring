---
layout: default
title: EntityRiskRatingRequest
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# EntityRiskRatingRequest

A proposed manual change to an entity risk rating. A second person approves it, and only then is a new EntityRiskRating version written. Imports and computed ratings do not need approval.

The EntityRiskRatingRequest table is in the Governance area of the database schema and has 19 columns.

Dynamic SQL may not read the EntityRiskRatingRequest table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## EntityRiskRatingRequest columns

```sql
CREATE TABLE "EntityRiskRatingRequest" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the rating belongs to.
    "KeyName" character varying(128) NOT NULL,
    -- The key field name of the entity, joins EntityRiskRating on KeyName.
    "KeyValue" character varying(256) NOT NULL,
    -- The key value of the entity, joins EntityRiskRating on KeyValue.
    "TierId" smallint NOT NULL,
    -- Enumeration (EntityRiskTier) proposed: 1 Low, 2 Medium, 3 High.
    "Score" double precision,
    -- The score proposed alongside the tier.
    "ReviewByDate" timestamp without time zone,
    -- UTC. The review date proposed.
    "Reason" character varying(500) NOT NULL,
    -- Why the change is proposed. Required.
    "BasedOnVersion" integer NOT NULL,
    -- The current rating version when the change was proposed, 0 when none. Approval is refused if the rating has changed since.
    "StateId" smallint NOT NULL,
    -- Enumeration (EntityRiskRequestState): 1 Pending, 2 Approved, 3 Rejected, 4 Retracted.
    "ResultingVersion" integer,
    -- The EntityRiskRating version written on approval.
    "RequestedUser" text NOT NULL,
    -- Who proposed it. Never the approver.
    "RequestedDate" timestamp without time zone NOT NULL,
    -- UTC. When it was proposed.
    "DecidedUser" text,
    -- Who approved, rejected or retracted it.
    "DecidedDate" timestamp without time zone,
    -- UTC. When it was decided.
    "DecisionNote" character varying(500),
    -- The reason given with the decision.
    "SuggestedTierId" smallint,
    -- Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High. The tier the evidence suggested when the change was proposed. Null when nothing was known about the key.
    "EvidenceJson" jsonb,
    -- The evidence held about the key when the change was proposed, with the factors behind the suggested tier, as shown to the approver.
    CONSTRAINT "PK_EntityRiskRatingRequest" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "EntityRiskRatingRequest" IS 'A proposed manual change to an entity risk rating. A second person approves it, and only then is a new EntityRiskRating version written. Imports and computed ratings do not need approval.';
```

## EntityRiskRatingRequest indexes

```sql
CREATE UNIQUE INDEX "IX_EntityRiskRatingRequest_Guid" ON "EntityRiskRatingRequest" USING btree ("Guid");
CREATE INDEX "IX_EntityRiskRatingRequest_State" ON "EntityRiskRatingRequest" USING btree ("TenantRegistryId", "StateId");
```

## EntityRiskRatingRequest relationships

The EntityRiskRatingRequest table joins to these tables:

```text
"EntityRiskRatingRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRatingRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the EntityRiskRatingRequest table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    EntityRiskRatingRequest["EntityRiskRatingRequest (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    EntityRiskRatingRequest }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityRiskRatingRequest", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## EntityRiskRatingRequest code

The EntityRiskRatingRequest table is mapped by the class `Jube.Data.Poco.EntityRiskRatingRequest` in `Jube.Data/Poco/EntityRiskRatingRequest.cs`.
