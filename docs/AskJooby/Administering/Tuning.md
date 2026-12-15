---
layout: default
title: Tuning
nav_order: 5
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Tuning Ask Jooby

## The situation

Ask Jooby usually reaches an answer that reads right. What goes wrong is how much it does on the way: documentation
searched again and again, tools called after there was already enough to answer, specialists sent out for a question
that needed one lookup. Tuning is the business of reducing that without making the answers worse, and the platform
records enough to do it on evidence.

## Where the effort goes

In the order of what it usually costs:

1. A domain specialist does the work of a specialist beneath it in SQL, listing tables, running statements and
   previewing rows, where one dedicated tool would have answered.
2. Every model call carries a large fixed prompt and tool schema, so each call avoided saves that much.
3. Documentation searches loop where the answer is not found: the model rephrases the query and searches again, up to
   the limit.
4. A question the wording rules do not recognise is routed by asking the model, which costs a call and can send it to
   the wrong specialist. See [Routing and context](../HowARunWorks/RoutingAndContext.html).

## The method

1. Take a period of ordinary use and, on the [Ask Jooby conversations page](ConversationSearch.html), read the runs that
   were right and the runs graded Heavy or Extreme, as described in [Run health](../HowARunWorks/RunHealth.html).
2. Label what you read. A run that was flagged Not what I asked, or judged Off ask, is the best evidence that it
   wandered.
3. For the measure concerned (tool calls, documentation searches, specialists sent out, calls after enough evidence),
   take the 95th percentile of the runs that were right and set the heavy threshold just above it. The query
   in [Staying on trail](../HowARunWorks/StayingOnTrail.html#choosing-the-thresholds) does this for model calls, tool
   calls and specialists off the plan.
4. Change one setting at a time on the [settings page](Settings.html), with a note. Each run carries the stamp of the
   settings it ran under, so a before and after comparison is straightforward.
5. Run to run variation on the same question can be as large as the effect of a setting, so judge a change on many runs
   and not on one.

## The settings to start with

| Setting                             | Default     | What it does                                                                                                                                    |
|-------------------------------------|-------------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `AskJoobyMaxSearchesPerTurn`        | 16          | Documentation searches one run may make. Nothing useful tends to happen after about a dozen.                                                    |
| `AskJoobyEffortHeavyRagSearches`    | 4           | Documentation searches that make a run Heavy.                                                                                                   |
| `AskJoobyEffortHeavyToolCalls`      | 10          | Tool calls that make a run Heavy.                                                                                                               |
| `AskJoobyEffortHeavyDelegations`    | 4           | Specialists sent out that make a run Heavy.                                                                                                     |
| `AskJoobyEffortHeavySpawnsOverPlan` | 2           | Specialists beyond the plan that make a run Heavy.                                                                                              |
| `AskJoobyEffortExtremeMultiplier`   | 2.0         | The multiple of a heavy threshold that makes a run Extreme.                                                                                     |
| `AskJoobyDriftMode`                 | 1 (Observe) | Leave on Observe until labelled runs support moving to Steer; see [Staying on trail](../HowARunWorks/StayingOnTrail.html#moving-up-the-ladder). |

Every run is graded for effort, including runs that train a model or follow a graph workflow, which are exempt only from
the drift signals. A tenant whose training runs are legitimately long raises the shared thresholds.

## Cost figures

A run's total cost is shown only when every part of it can be priced: the chat model's tokens and the embedding of any
documentation search. Where a rate is missing for either, the total is left blank rather than shown as a partial figure,
so check the fee table before reading a blank as free. The calls the router makes to choose a specialist by meaning are
not priced.
