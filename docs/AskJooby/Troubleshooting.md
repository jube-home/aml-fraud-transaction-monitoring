---
layout: default
title: Ask Jooby Troubleshooting
nav_order: 7
parent: Ask Jooby
---

# Ask Jooby troubleshooting

Each entry gives what you see, why, and what to do.
The [Ask Jooby conversations page](Administering/ConversationSearch.md) shows what a run actually did and why it ended,
and is the place to look before judging an answer.

## Ask Jooby is missing, or says it is not configured

*Cause:* `EnableAskJooby` is not True, no chat model or key is configured, or you lack permission 65.

*Do:* check the settings in [Environment Variables](../Concepts/EnvironmentVariables/index.md) and your role.

## It says the Pasture is still being loaded

*Cause:* the documentation corpus is not yet loaded or embedded.

*Do:* see [RAG corpus troubleshooting](RagCorpus/Troubleshooting/index.md).

## A search finds nothing that should be there

*Cause:* the relevance floor (`AskJoobyRelevanceFloor`) is set too high for the reranker, or the page has not reached
the corpus.

*Do:* unset the floor and calibrate it as described
in [Relevance and Continue](HowARunWorks/RelevanceAndResume.md#calibrating-the-floor).

## A run does far too much, or repeats itself

*Do:* see [Tuning](Administering/Tuning.md) and the table of symptoms
in [Settings and Run Limits](Administering/Settings.md).

## A run ends early

*You see:* a note under the answer saying why, and a Continue button.

*Cause:* a limit on time, model calls, tool calls, specialists or tokens was reached, or the run was stopped.

*Do:* choose Continue, or raise the limit named on the settings page.

## A model cannot run Ask Jooby, or its benchmark shows no score

*Cause:* the compatibility check of the model failed a blocking probe, which holds its viability score at zero, or there
is no baseline run to measure it against, or the asks of the run were lost to provider errors, which are not counted as
the model's failures.

*Do:* open the record of the check, read the probe that failed and what to change, and
see [Model compatibility check](Administering/ModelCompatibility.md). Mark one profile as the baseline and run its
benchmark to give every other model a score. See [Model benchmark](Administering/ModelBenchmark.md).

## A message is refused with a wait

*Cause:* the rate limits per user or tenant (HTTP 429 with `Retry-After`).

*Do:* wait, or see [Using Ask Jooby](Using/index.md#limits).

## The total cost of a run is blank

*Cause:* part of the run has no price, usually the embedding band of a run that searched the documentation, or a
reranker with no rate. A rate is held for `bge-reranker` models and for `qwen3-reranker-0.6b`.

*Do:* set the rate on the fee table. See [Settings](Administering/Settings.md#pricing-the-calls).

## A file is refused

*Cause:* its content does not match its extension, it is over a limit, or it is a protected, unreadable or screened
document.

*Do:* see the [attachment limits](Using/index.md#attachments).
