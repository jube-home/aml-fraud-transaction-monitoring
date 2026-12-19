---
layout: default
title: AskJoobyRerankFee
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyRerankFee

Kept apart from AskJoobyEndpointFee because a reranker's billing unit varies by provider -- a hosted BGE Reranker v2 m3 may bill per token, while a self-hosted cross encoder with no usage reporting can only be priced per document compared. Both rate columns are nullable and a row sets whichever one its provider actually bills on; pricing (see AskJoobyConversationService.PriceRerankCalls) prefers RatePerMillionTokensCompared against AskJoobyRerankCall.TokensCompared when both are present, falling back to RatePerDocumentCompared against DocumentsCompared otherwise. Read live by AskJoobyCostRegistryRefreshService the same way AskJoobyEndpointFee is.

The AskJoobyRerankFee table is in the Ask Jooby area of the database schema and has 6 columns.

Dynamic SQL may read the AskJoobyRerankFee table.

## AskJoobyRerankFee columns

```sql
CREATE TABLE "AskJoobyRerankFee" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "ModelTypeId" smallint NOT NULL,
    -- See Jube.Data.Repository.Models.AskJoobyModelType. 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B.
    "RatePerDocumentCompared" double precision,
    "RatePerMillionTokensCompared" double precision,
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyRerankFee" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyRerankFee" IS 'Kept apart from AskJoobyEndpointFee because a reranker''s billing unit varies by provider -- a hosted BGE Reranker v2 m3 may bill per token, while a self-hosted cross encoder with no usage reporting can only be priced per document compared. Both rate columns are nullable and a row sets whichever one its provider actually bills on; pricing (see AskJoobyConversationService.PriceRerankCalls) prefers RatePerMillionTokensCompared against AskJoobyRerankCall.TokensCompared when both are present, falling back to RatePerDocumentCompared against DocumentsCompared otherwise. Read live by AskJoobyCostRegistryRefreshService the same way AskJoobyEndpointFee is.';
```

## AskJoobyRerankFee indexes

```sql
CREATE UNIQUE INDEX "IX_AskJoobyRerankFee_ModelTypeId" ON "AskJoobyRerankFee" USING btree ("ModelTypeId");
```

## AskJoobyRerankFee relationships

The AskJoobyRerankFee table has no declared, mapped or by name relationships.

## AskJoobyRerankFee code

The AskJoobyRerankFee table is mapped by the class `Jube.Data.Poco.AskJoobyRerankFee` in `Jube.Data/Poco/AskJoobyRerankFee.cs`.
