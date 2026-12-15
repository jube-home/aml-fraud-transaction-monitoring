---
layout: default
title: Orchestration Runtime
nav_order: 1
parent: Agent Hierarchy
grand_parent: Ask Jooby
---

# Orchestration: models, the plan gate and prompt caching

Beneath the [agent hierarchy](index.md) sit three things that every run shares: the models each role runs on, the plan
gate in front of delegation, and a prompt layout that keeps a conversation's preamble from being paid for again on every
run.

## Models

| Role           | Setting                   | What it does                                                                                                                                                                                                                                                               |
|----------------|---------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Executor       | `AskJoobyModel`           | Every agent run, the main agent and the specialists it sends out.                                                                                                                                                                                                          |
| Critic (Jadek) | `AskJoobyValidationModel` | Checks each substantive reply against what the documentation and the tool results support, and whether it addresses the request. It searches the Pasture itself and judges against retrieved text rather than its own prior. It is switched by `AskJoobyEnableValidation`. |

Both default to the same chat model, and either can be pointed at another, as set out
in [Environment Variables](../../Concepts/EnvironmentVariables/index.md). A critic drawn from a different model family
is more independent of the executor. Thinking is off by default (`AskJoobyEnableThinking`) and is not a substitute for a
plan.

## The plan gate

The main agent writes a plan for any run that will use more than two tool calls or any delegation, with the `WritePlan`
tool, and specialists do not plan. In required mode (`AskJoobyPlanMode` 2) the first hand-over without a plan is
refused, once. A hand-over to several stables at once always needs a plan, and every unplanned hand-over is counted. A
plan is checked in code, not by asking a model, before any specialist runs.
See [The plan and the anchor](../HowARunWorks/RunPlan.md)
and [Orchestration Tools](../HowARunWorks/OrchestrationTools.md).

## Validate first, findings are authoritative

Every agent receives the same direction: anything written that has a validator (SQL, R, rule expressions) is validated
before it is run, the agent loops on the validator's findings until they are clean, treats each finding (code, message,
line and column, and a "did you mean" drawn only from names the caller may use) as authoritative, never retries an
unchanged artefact and never asks the user about a fault the validator has described. A database rejection carries only
a SQLSTATE code, and database error text is never shown to an agent or a browser. This is enforced and not only asked:
`RunSqlQuery` validates the statement itself and refuses one that has a finding, and every R script is validated before
it is executed. Validating and then running is treated as the expected pair rather than a repeated call.

## Prompt caching

An inference provider that caches a prompt prefix matches it byte for byte, so two things decide whether a conversation
pays for its own preamble once or on every run.

The first is routing. Every request carries the header `X-Model-Affinity` set to the identifier of the conversation,
asking the provider to keep sending that conversation to the worker already holding its prefix. It covers the main
agent, every specialist, the validator, the suggestions call and the embeddings.

The second is layout: static first, volatile last, everywhere. The specialist list is sorted so that it is stable, the
validator and reviser lead with their unchanging criteria and append the question and reply, and the page the caller
happens to be on is appended to their message rather than put before it, as it changes as they move around within one
conversation.

## Limits across a run

Limits on model calls, tool calls, specialists sent out, hand-backs, time, tokens and identical repeated calls apply
across the whole tree of agents of a run, as described
under [Orchestration Tools](../HowARunWorks/OrchestrationTools.md) and [Settings](../Administering/Settings.md).
Delegation depth is limited by `AskJoobyMaxSpawnDepth` (4).

Writing is guarded in the same way for every agent: a write waits for your approval, and a restore point is taken
immediately before it.
