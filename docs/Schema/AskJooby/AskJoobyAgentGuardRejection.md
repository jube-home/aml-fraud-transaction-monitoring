---
layout: default
title: AskJoobyAgentGuardRejection
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAgentGuardRejection

One AgentGuard rule firing against this conversation, recorded whether the rule blocked the turn outright or only redacted part of it: the chat widget and the thrown exception already say so to whoever is in the conversation at the time, but neither persists anywhere, so a deployment asking how often its guardrails actually fire, and on what, had no record to ask it of. Deliberately holds no raw rejected text -- AgentGuard's own decision ledger is hash-only by default for exactly this reason, and a bank platform follows that default rather than inventing a reason to store what got blocked verbatim.

The AskJoobyAgentGuardRejection table is in the Ask Jooby area of the database schema and has 10 columns.

Dynamic SQL may not read the AskJoobyAgentGuardRejection table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyAgentGuardRejection columns

```sql
CREATE TABLE "AskJoobyAgentGuardRejection" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "TenantRegistryId" integer,
    "PhaseId" smallint,
    -- GuardrailContext.Phase at the moment the rule ran: Input for a rule screening what the caller sent before any agent saw it, Output for one screening what an agent tried to persist, call, or receive back.
    "PipelineName" character varying(255),
    -- The GuardrailPolicyBuilder name given at the call site that ran this rule -- askjooby-input-injection, askjooby-memory-sensitive-data, askjooby-tool-call-guard, or askjooby-tool-result-guard -- which says which of AskJooby's four guard chokepoints this row came from.
    "RuleName" character varying(255),
    -- Which individual rule inside the pipeline actually fired, e.g. prompt-injection or secrets-detection -- a pipeline runs several rules in order and only the one that matched is named here.
    "Reason" text,
    "ActionId" smallint,
    -- Blocked when the rule stopped the turn outright, Modified when it only redacted part of the content and let the rest through -- AskJoobySensitiveDataGuard's PII rule is the only rule wired up today that ever produces Modified rather than Blocked.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyAgentGuardRejection" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyAgentGuardRejection" IS 'One AgentGuard rule firing against this conversation, recorded whether the rule blocked the turn outright or only redacted part of it: the chat widget and the thrown exception already say so to whoever is in the conversation at the time, but neither persists anywhere, so a deployment asking how often its guardrails actually fire, and on what, had no record to ask it of. Deliberately holds no raw rejected text -- AgentGuard''s own decision ledger is hash-only by default for exactly this reason, and a bank platform follows that default rather than inventing a reason to store what got blocked verbatim.';
```

## AskJoobyAgentGuardRejection indexes

```sql
CREATE INDEX "IX_AskJoobyAgentGuardRejection_AskJoobyConversationId" ON "AskJoobyAgentGuardRejection" USING btree ("AskJoobyConversationId");
CREATE INDEX "IX_AskJoobyAgentGuardRejection_CreatedDate" ON "AskJoobyAgentGuardRejection" USING btree ("CreatedDate");
```

## AskJoobyAgentGuardRejection relationships

The AskJoobyAgentGuardRejection table joins to these tables:

```text
"AskJoobyAgentGuardRejection"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL)
"AskJoobyAgentGuardRejection"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "AskJoobyAgentGuardRejection" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyAgentGuardRejection table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyAgentGuardRejection["AskJoobyAgentGuardRejection (not readable by dynamic SQL)"] {
        int Id PK
        int AskJoobyConversationId
        int TenantRegistryId
    }
    AskJoobyConversation {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyAgentGuardRejection }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name, not readable by dynamic SQL"
    AskJoobyAgentGuardRejection }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "AskJoobyAgentGuardRejection", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyAgentGuardRejection code

The AskJoobyAgentGuardRejection table is mapped by the class `Jube.Data.Poco.AskJoobyAgentGuardRejection` in `Jube.Data/Poco/AskJoobyAgentGuardRejection.cs`.
