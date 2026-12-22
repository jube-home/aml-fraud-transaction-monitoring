---
layout: default
title: ModelGovernanceRecord
parent: Governance Tables
grand_parent: Database Schema
generated: schema-constitution
---

# ModelGovernanceRecord

The governance statement for one model: who owns it, what it is for, how risky it is and how a person oversees it. Append only: each save is a new version and the highest is current. Feeds the model inventory.

The ModelGovernanceRecord table is in the Governance area of the database schema and has 12 columns.

Dynamic SQL may not read the ModelGovernanceRecord table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## ModelGovernanceRecord columns

```sql
CREATE TABLE "ModelGovernanceRecord" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the model belongs to.
    "KindId" smallint NOT NULL,
    -- Enumeration (ModelGovernanceKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.
    "ModelGuid" uuid NOT NULL,
    -- The Guid of the model the statement is about. Joins EntityAnalysisModel, ExhaustiveSearchInstance, AskJoobyAnalyticsTrainedModel or EntityAnalysisModelHttpAdaptation on Guid according to KindId.
    "Version" integer NOT NULL,
    -- Starts at 1 and rises with each save; the highest is current.
    "OwnerUser" character varying(200) NOT NULL,
    -- The name of the user accountable for the model, chosen from the users of the tenant who hold Read Write Model.
    "IntendedPurpose" character varying(2000) NOT NULL,
    -- What the model is for and the decisions it informs.
    "RiskTierId" smallint NOT NULL,
    -- Enumeration (ModelRiskTier): 1 Low, 2 Medium, 3 High.
    "HumanOversight" character varying(2000) NOT NULL,
    -- How a person reviews or can override what the model does.
    "NextReviewDate" timestamp without time zone,
    -- UTC. When the model is next due a governance review.
    "CreatedUser" text NOT NULL,
    -- Who saved this version.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When this version was saved.
    CONSTRAINT "PK_ModelGovernanceRecord" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "ModelGovernanceRecord" IS 'The governance statement for one model: who owns it, what it is for, how risky it is and how a person oversees it. Append only: each save is a new version and the highest is current. Feeds the model inventory.';
```

## ModelGovernanceRecord indexes

```sql
CREATE UNIQUE INDEX "IX_ModelGovernanceRecord_Version" ON "ModelGovernanceRecord" USING btree ("TenantRegistryId", "KindId", "ModelGuid", "Version");
```

## ModelGovernanceRecord relationships

The ModelGovernanceRecord table joins to these tables:

```text
"ModelGovernanceRecord"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelGovernanceRecord" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the ModelGovernanceRecord table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    ModelGovernanceRecord["ModelGovernanceRecord (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    ModelGovernanceRecord }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ModelGovernanceRecord", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## ModelGovernanceRecord code

The ModelGovernanceRecord table is mapped by the class `Jube.Data.Poco.ModelGovernanceRecord` in `Jube.Data/Poco/ModelGovernanceRecord.cs`.
