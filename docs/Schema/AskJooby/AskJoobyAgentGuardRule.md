---
layout: default
title: AskJoobyAgentGuardRule
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyAgentGuardRule

One configurable row per AgentGuard rule, read by AskJoobyInjectionGuard.ResolveRule to decide whether that rule is enabled (and, for the two topic-boundary rules, what topics it should judge against). A rule with no row here is not an unconfigured gap -- it means the platform's own shipped default applies, which is enabled with the built-in topics for every rule except TopicBoundaryInput (see AskJoobyInjectionGuardSettings.ChatInputTopicBoundaryEnabledByDefault, off by default: enterprise on-prem deployments reported it rejecting ordinary, on-platform requests often enough to be unworkable). A row only needs to exist here when a tenant wants something other than that shipped default, so this table is expected to stay empty on an otherwise-default deployment.

The AskJoobyAgentGuardRule table is in the Ask Jooby area of the database schema and has 8 columns.

Dynamic SQL may not read the AskJoobyAgentGuardRule table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## AskJoobyAgentGuardRule columns

```sql
CREATE TABLE "AskJoobyAgentGuardRule" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "RuleId" smallint,
    -- See Jube.Data.Repository.Models.AskJoobyGuardRule. 1=TopicBoundaryInput (always the Input phase, off by platform default), 2=TopicBoundaryOutput (always the Output phase, on by platform default), 3=ToolContentScreening (injection/secrets screening of retrieved tool content -- never runs the topic-boundary LLM judge, since a decontextualised row of the platform's own data has no topic of its own to misjudge), 4=ChatInputPromptInjection (the regex and Defender ONNX prompt-injection screen over a caller's own typed chat message or attachment; secrets detection and the topic boundary are governed separately and are not affected by this row).
    "Enabled" boolean DEFAULT (true) NOT NULL,
    "GuidanceText" text,
    -- An operator-supplied replacement for the rule's own default allowed-topics text. Null keeps the built-in topics.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    "UpdatedDate" timestamp without time zone,
    "UpdatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyAgentGuardRule" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyAgentGuardRule" IS 'One configurable row per AgentGuard rule, read by AskJoobyInjectionGuard.ResolveRule to decide whether that rule is enabled (and, for the two topic-boundary rules, what topics it should judge against). A rule with no row here is not an unconfigured gap -- it means the platform''s own shipped default applies, which is enabled with the built-in topics for every rule except TopicBoundaryInput (see AskJoobyInjectionGuardSettings.ChatInputTopicBoundaryEnabledByDefault, off by default: enterprise on-prem deployments reported it rejecting ordinary, on-platform requests often enough to be unworkable). A row only needs to exist here when a tenant wants something other than that shipped default, so this table is expected to stay empty on an otherwise-default deployment.';
```

## AskJoobyAgentGuardRule indexes

```sql
CREATE UNIQUE INDEX "IX_AskJoobyAgentGuardRule_RuleId" ON "AskJoobyAgentGuardRule" USING btree ("RuleId");
```

## AskJoobyAgentGuardRule relationships

The AskJoobyAgentGuardRule table has no declared, mapped or by name relationships.

## AskJoobyAgentGuardRule code

The AskJoobyAgentGuardRule table is mapped by the class `Jube.Data.Poco.AskJoobyAgentGuardRule` in `Jube.Data/Poco/AskJoobyAgentGuardRule.cs`.
