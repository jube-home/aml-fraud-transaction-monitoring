---
layout: default
title: AskJoobyModelCall
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyModelCall

One call to a language model within a run, with the model used, the tokens in and out, why it stopped, and how long it took to first chunk and in total. This is where the token cost of a turn is measured.

The AskJoobyModelCall table is in the Ask Jooby area of the database schema and has 13 columns.

Dynamic SQL may read the AskJoobyModelCall table.

## AskJoobyModelCall columns

```sql
CREATE TABLE "AskJoobyModelCall" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyRunId" integer,
    "ModelTypeId" smallint,
    -- See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown (the provider reported a model string this deployment does not recognise), 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.
    "InputTokens" integer,
    "OutputTokens" integer,
    "FinishReasonId" smallint,
    "DurationMs" bigint,
    "FirstChunkMs" bigint,
    "CreatedDate" timestamp without time zone,
    "CachedInputTokens" integer,
    -- How many of InputTokens the provider served from its prompt cache on this call, read from whichever cache count the provider reports. Null means the provider reported no cache figure at all on this call, which is not the same as zero: zero means it reported a miss. Prompt caching is best effort, so zero on a repeated identical prefix is expected from time to time and only a sustained run of zeroes indicates caching is not working.
    "PromptPrefixHash" character varying(32),
    -- A hash of the very start of what was sent to the provider on this call -- the system message, which is what a prompt cache matches from token zero. It exists to answer one question that cannot be answered from the outside: when a call reports no cached tokens, was the prefix the provider saw actually identical to the last one. Two calls sharing this hash and still reporting zero in CachedInputTokens point at the provider routing them to different workers; two calls differing in it point at something rewriting the prompt on our side.
    "UsageCountsJson" text,
    -- Every additional usage figure the provider reported on this call, as the JSON object it arrived as, rather than only the handful of fields mapped to columns. It exists because a figure that is absent and a figure that is present under an unexpected name look identical once the mapping has run: CachedInputTokens being null says the reader found no cache key, not that the provider sent none. Reading this column shows exactly what did arrive, which is what a provider asks for when a reported figure is disputed. Null means the provider reported no additional counts at all.
    "PromptDetailCachedTokens" integer,
    -- The provider's own cached-token figure as reported in the nested OpenAI-compatible field prompt_tokens_details.cached_tokens, kept apart from CachedInputTokens deliberately: that column is filled from cache_read_input_tokens or any other cache-and-token key the reader can find, and the two are different fields that a provider may populate independently. Holding both means a disagreement between them is visible rather than resolved silently by whichever the reader happened to check first.
    CONSTRAINT "PK_AskJoobyModelCall" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AskJoobyModelCall_AskJoobyRunId_AskJoobyRun_Id" FOREIGN KEY ("AskJoobyRunId") REFERENCES "AskJoobyRun" ("Id")
);
COMMENT ON TABLE "AskJoobyModelCall" IS 'One call to a language model within a run, with the model used, the tokens in and out, why it stopped, and how long it took to first chunk and in total. This is where the token cost of a turn is measured.';
```

## AskJoobyModelCall indexes

```sql
CREATE INDEX "IX_AskJoobyModelCall_AskJoobyRunId" ON "AskJoobyModelCall" USING btree ("AskJoobyRunId");
```

## AskJoobyModelCall relationships

The AskJoobyModelCall table joins to these tables:

```text
"AskJoobyModelCall"."AskJoobyRunId" = "AskJoobyRun"."Id" (declared, many to zero or one)
```

The diagram of the AskJoobyModelCall table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyModelCall {
        int Id PK
        int AskJoobyRunId FK
    }
    AskJoobyRun {
        int Id PK
    }
    AskJoobyModelCall }o--o| AskJoobyRun : "AskJoobyRunId = Id, declared"
```

Every entity in the diagram is named exactly as its table.

## AskJoobyModelCall code

The AskJoobyModelCall table is mapped by the class `Jube.Data.Poco.AskJoobyModelCall` in `Jube.Data/Poco/AskJoobyModelCall.cs`.
