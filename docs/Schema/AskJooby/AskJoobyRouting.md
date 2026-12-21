---
layout: default
title: AskJoobyRouting
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyRouting

One routing decision, which is the parent of the runs it produced: routing is what decides which agent a turn is handed to, so it is written before any run exists. Stage says which of the router's three tiers actually decided, and the two embedding counts say whether an embedding provider was reached for on that call and in how many round trips.

The AskJoobyRouting table is in the Ask Jooby area of the database schema and has 13 columns.

Dynamic SQL may read the AskJoobyRouting table.

## AskJoobyRouting columns

```sql
CREATE TABLE "AskJoobyRouting" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "TenantRegistryId" integer,
    "Task" text,
    "Stage" integer,
    -- Which tier of the router decided. 1 Pattern, a regular expression matched and nothing was called. 2 Embedding, similarity against the routing exemplars settled it. 3 Model, both cheaper tiers declined and a model was asked. 4 Default, nothing decided and the generalist was used. 5 NoCandidates, the caller's permissions left no routable domain at all. 6 Continuity, a graph directed workflow in this conversation still had steps outstanding, so the agent carrying it kept the turn. 7 Conversation, the message read as a follow up to the previous turn, because it was short, referred back to it or was close in meaning to what that agent handles, and nothing clearly pointed to another subject, so the agent that answered the previous turn kept it without a model being asked. 8 Pinned, the caller named the agent, as a process agent step does, so no routing was done. 9 Safeguard, the model chose an agent but another agent was far closer in meaning to the question, so the closer agent was used instead.
    "AgentType" character varying(255),
    "Score" double precision,
    -- The best cosine similarity found against any routing exemplar, where the embedding tier ran. Null where it did not. Compared against RoutingRules.EmbeddingConfidenceThreshold to decide whether the embedding tier was confident enough to settle it.
    "EmbeddingRequests" integer,
    -- How many embedding round trips this routing decision made. The cost that matters is the number of requests rather than the number of values: one request covering every exemplar and one request per exemplar are identical work and nearly a minute apart.
    "EmbeddingValues" integer,
    -- How many strings were embedded across those requests, being the live task plus any routing exemplar not already cached in this process.
    "DurationMs" bigint,
    "Error" text,
    -- Why the embedding tier was skipped, where it failed. The tier is an optimisation and its failure falls through to the model tier rather than losing the turn, so a value here means the turn succeeded but paid for the more expensive tier.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyRouting" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyRouting" IS 'One routing decision, which is the parent of the runs it produced: routing is what decides which agent a turn is handed to, so it is written before any run exists. Stage says which of the router''s three tiers actually decided, and the two embedding counts say whether an embedding provider was reached for on that call and in how many round trips.';
```

## AskJoobyRouting indexes

```sql
CREATE INDEX "IX_AskJoobyRouting_AskJoobyConversationId" ON "AskJoobyRouting" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyRouting_CreatedDate" ON "AskJoobyRouting" USING btree ("CreatedDate");
```

## AskJoobyRouting relationships

The AskJoobyRouting table joins to these tables:

```text
"AskJoobyRouting"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"AskJoobyRouting"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the AskJoobyRouting table:

```text
"AskJoobyRun"."AskJoobyRoutingId" = "AskJoobyRouting"."Id" (by name, many to zero or one)
```

The diagram of the AskJoobyRouting table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyRouting {
        int Id PK
        int AskJoobyConversationId
        int TenantRegistryId
    }
    AskJoobyRun {
        int AskJoobyRoutingId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyRouting }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name"
    AskJoobyRouting }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    AskJoobyRun }o..o| AskJoobyRouting : "AskJoobyRoutingId = Id, by name"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyRouting code

The AskJoobyRouting table is mapped by the class `Jube.Data.Poco.AskJoobyRouting` in `Jube.Data/Poco/AskJoobyRouting.cs`.
