---
layout: default
title: AskJoobyEndpointFee
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyEndpointFee

Per-kind token pricing for everything that bills per token -- chat completions and embeddings alike. EndpointKind is the real key, one to many: AskJooby deliberately runs one opinionated model per kind rather than letting a user or the model itself choose one, so pricing never needed to match the provider's literal model-name string -- it only ever needed to know which kind of call this was and when it happened. Several rows may share an EndpointKind, each a day/time band (Monday..Sunday plus StartTimeOfDay/EndTimeOfDay, both inclusive, a band wrapping past midnight when StartTimeOfDay \> EndTimeOfDay), which is how an off-peak pricing matrix is expressed -- a single row covering the whole day uses StartTimeOfDay=00:00:00, EndTimeOfDay=23:59:59, the latest instant a Postgres time column can hold. Read live by AskJoobyCostRegistryRefreshService on an interval rather than cached for the life of the process, so a rate change here takes effect without a restart. RateCachedInputPerMillionTokens prices the subset of a call's InputTokens the provider served from its prompt cache (see AskJoobyModelCall.CachedInputTokens); the remainder of InputTokens, never the whole figure, is priced at RateInputPerMillionTokens. RateOutputPerMillionTokens is null for an embedding row, which has no output side.

The AskJoobyEndpointFee table is in the Ask Jooby area of the database schema and has 16 columns.

Dynamic SQL may read the AskJoobyEndpointFee table.

## AskJoobyEndpointFee columns

```sql
CREATE TABLE "AskJoobyEndpointFee" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "EndpointKindId" smallint NOT NULL,
    -- See Jube.Data.Repository.Models.AskJoobyEndpointKind. 1=Chat, 2=Embedding.
    "Monday" boolean DEFAULT (true) NOT NULL,
    "Tuesday" boolean DEFAULT (true) NOT NULL,
    "Wednesday" boolean DEFAULT (true) NOT NULL,
    "Thursday" boolean DEFAULT (true) NOT NULL,
    "Friday" boolean DEFAULT (true) NOT NULL,
    "Saturday" boolean DEFAULT (true) NOT NULL,
    "Sunday" boolean DEFAULT (true) NOT NULL,
    "StartTimeOfDay" time without time zone NOT NULL,
    "EndTimeOfDay" time without time zone NOT NULL,
    "RateInputPerMillionTokens" double precision NOT NULL,
    "RateCachedInputPerMillionTokens" double precision,
    "RateOutputPerMillionTokens" double precision,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyEndpointFee" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyEndpointFee" IS 'Per-kind token pricing for everything that bills per token -- chat completions and embeddings alike. EndpointKind is the real key, one to many: AskJooby deliberately runs one opinionated model per kind rather than letting a user or the model itself choose one, so pricing never needed to match the provider''s literal model-name string -- it only ever needed to know which kind of call this was and when it happened. Several rows may share an EndpointKind, each a day/time band (Monday..Sunday plus StartTimeOfDay/EndTimeOfDay, both inclusive, a band wrapping past midnight when StartTimeOfDay > EndTimeOfDay), which is how an off-peak pricing matrix is expressed -- a single row covering the whole day uses StartTimeOfDay=00:00:00, EndTimeOfDay=23:59:59, the latest instant a Postgres time column can hold. Read live by AskJoobyCostRegistryRefreshService on an interval rather than cached for the life of the process, so a rate change here takes effect without a restart. RateCachedInputPerMillionTokens prices the subset of a call''s InputTokens the provider served from its prompt cache (see AskJoobyModelCall.CachedInputTokens); the remainder of InputTokens, never the whole figure, is priced at RateInputPerMillionTokens. RateOutputPerMillionTokens is null for an embedding row, which has no output side.';
```

## AskJoobyEndpointFee indexes

```sql
CREATE INDEX "IX_AskJoobyEndpointFee_EndpointKindId" ON "AskJoobyEndpointFee" USING btree ("EndpointKindId");
```

## AskJoobyEndpointFee relationships

The AskJoobyEndpointFee table has no declared, mapped or by name relationships.

## AskJoobyEndpointFee code

The AskJoobyEndpointFee table is mapped by the class `Jube.Data.Poco.AskJoobyEndpointFee` in `Jube.Data/Poco/AskJoobyEndpointFee.cs`.
