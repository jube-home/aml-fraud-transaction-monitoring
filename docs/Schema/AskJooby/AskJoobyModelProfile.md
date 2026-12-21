---
layout: default
title: AskJoobyModelProfile
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyModelProfile

One candidate model on one endpoint that the Model Benchmark page can check for compatibility and benchmark against the Ask Jooby golden asks. Platform wide, for the landlord; it holds no tenant data and nothing in it changes how the live platform calls its own models. The api key is held protected in ProtectedApiKey and is never returned.

The AskJoobyModelProfile table is in the Ask Jooby area of the database schema and has 29 columns.

Dynamic SQL may not read the AskJoobyModelProfile table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyModelProfile columns

AskJoobyModelProfile: columns 1 to 15 of 29.

```sql
CREATE TABLE "AskJoobyModelProfile" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The public identity of the profile.
    "Name" character varying(200) NOT NULL,
    -- The name the landlord gave the profile, unique among live profiles regardless of case.
    "Description" character varying(2000),
    -- Optional free text describing what the profile is for, up to 2000 characters. NULL when none was entered.
    "Endpoint" character varying(500) NOT NULL,
    -- The base address of the OpenAI compatible endpoint, ending at the version segment, for example https://host/v1. It carries no credentials, query or route.
    "Model" character varying(200) NOT NULL,
    -- The model name sent to the endpoint.
    "ProtectedApiKey" text,
    -- The api key of the endpoint, encrypted with a key derived from the server secret and bound to this row. Never returned by any operation; NULL when no key has been set.
    "ThinkingDialectId" smallint DEFAULT (1) NOT NULL,
    -- Enumeration (ThinkingDialect): 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs. How the request asks the model to think or not.
    "EnableThinking" smallint DEFAULT (0) NOT NULL,
    -- 1 when runs of this profile ask the model to reason, otherwise 0.
    "ThinkingEffort" smallint DEFAULT (1) NOT NULL,
    -- The reasoning effort from 0 to 3 sent when thinking is on and the dialect has an effort.
    "Temperature" double precision,
    -- The sampling temperature from 0 to 2. NULL leaves the choice to the provider.
    "MaxOutputTokens" integer,
    -- The most tokens one model reply may hold. NULL uses the platform setting.
    "ContextWindowTokens" integer,
    -- The context window the operator has configured the server for, in tokens. NULL when not stated.
    "MemoryTierId" smallint NOT NULL,
    -- Enumeration (AskJoobyModelMemoryTier): 1 CpuOnly, 2 Gpu8, 3 Gpu16, 4 Gpu24, 5 Larger, 6 Hosted. The graphics memory the model needs when run locally.
    "ParameterBillions" double precision
    -- The size of the model in billions of parameters, used to order models within a tier. NULL when unknown.
);
COMMENT ON TABLE "AskJoobyModelProfile" IS 'One candidate model on one endpoint that the Model Benchmark page can check for compatibility and benchmark against the Ask Jooby golden asks. Platform wide, for the landlord; it holds no tenant data and nothing in it changes how the live platform calls its own models. The api key is held protected in ProtectedApiKey and is never returned.';
```

AskJoobyModelProfile: columns 16 to 29 of 29.

```sql
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "InputPricePerMillion" double precision;
-- The price of a million input tokens, used to cost a run. NULL when unknown.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "OutputPricePerMillion" double precision;
-- The price of a million output tokens, used to cost a run. NULL when unknown.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "ThirdParty" smallint DEFAULT (1) NOT NULL;
-- 1 when prompts sent to this endpoint leave the organisation, which drives the wording of the confirmation before a run.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "Baseline" smallint DEFAULT (0) NOT NULL;
-- 1 for the profile every comparison is measured against. At most one live profile has 1.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "Active" smallint DEFAULT (1) NOT NULL;
-- 1 when the profile can be run, 0 when it has been switched off.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "Version" integer DEFAULT (0) NOT NULL;
-- The number of the latest change made to the profile.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "CreatedDate" timestamp without time zone NOT NULL;
-- UTC. When the profile was created.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "CreatedUser" character varying(450) NOT NULL;
-- The landlord user who created the profile.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "UpdatedDate" timestamp without time zone;
-- UTC. When the profile was last changed.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "UpdatedUser" character varying(450);
-- The landlord user who last changed the profile.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "Deleted" smallint DEFAULT (0) NOT NULL;
-- 1 when the profile has been logically deleted, otherwise 0.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "DeletedDate" timestamp without time zone;
-- UTC. When the profile was logically deleted.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "DeletedUser" character varying(450);
-- The user who logically deleted the profile.
ALTER TABLE "AskJoobyModelProfile" ADD COLUMN "PlanningCallThinking" smallint DEFAULT (0) NOT NULL;
-- 1 when runs of this profile ask the model to reason on the first call only, the one that writes the plan, at the effort set for the profile, otherwise 0. Has no effect when reasoning is on for every call.
```

AskJoobyModelProfile: constraints.

```sql
ALTER TABLE "AskJoobyModelProfile" ADD CONSTRAINT "PK_AskJoobyModelProfile" PRIMARY KEY ("Id");
```

## AskJoobyModelProfile indexes

```sql
CREATE UNIQUE INDEX "UX_AskJoobyModelProfile_Baseline" ON "AskJoobyModelProfile" USING btree ("Baseline") WHERE "Baseline" = 1 AND "Deleted" = 0;
CREATE UNIQUE INDEX "UX_AskJoobyModelProfile_Guid" ON "AskJoobyModelProfile" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_AskJoobyModelProfile_Name" ON "AskJoobyModelProfile" USING btree ((lower("Name"))) WHERE "Deleted" = 0;
```

## AskJoobyModelProfile relationships

These tables join to the AskJoobyModelProfile table:

```text
"AskJoobyBenchmarkInstance"."AskJoobyModelProfileId" = "AskJoobyModelProfile"."Id" (declared, many to one, "AskJoobyBenchmarkInstance" not readable by dynamic SQL, "AskJoobyModelProfile" not readable by dynamic SQL)
```

The diagram of the AskJoobyModelProfile table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyBenchmarkInstance["AskJoobyBenchmarkInstance (not readable by dynamic SQL)"] {
        int AskJoobyModelProfileId FK
    }
    AskJoobyModelProfile["AskJoobyModelProfile (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyBenchmarkInstance }o--|| AskJoobyModelProfile : "AskJoobyModelProfileId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyBenchmarkInstance", "AskJoobyModelProfile". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyModelProfile code

The AskJoobyModelProfile table is mapped by the class `Jube.Data.Poco.AskJoobyModelProfile` in `Jube.Data/Poco/AskJoobyModelProfile.cs`.
