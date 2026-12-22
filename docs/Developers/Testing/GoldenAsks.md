---
layout: default
title: Golden asks
nav_order: 30
parent: Testing
grand_parent: Developers
---

# Golden asks

## The situation

To tune a run you need real asks with a known good outcome, so that a change to a setting or to the code can be judged
against something. The golden ask corpus is that: one realistic ask for each row of
the [capability matrix](../../AskJooby/Using/Capabilities.md), written in an analyst's words, with what a good answer
touches and what it must not do. It ships inside the product as an embedded resource,
`Jube.Service/Query/AskJoobyBenchmark/Corpus/golden-asks.json`, and the runner and the judge that score a run are
product code in the same folder, shared by these tests and by any tool that runs the corpus against a model. The results
file a run writes has the same format wherever it came from.
The [model benchmark](../../AskJooby/Administering/ModelBenchmark.md) of Ask Jooby runs this same corpus against any
model profile and stores each ask result.

## What an ask holds

Each ask has an id, the capability row it tests, the area, the ask text, the tools a good answer touches, the evidence
it should quote, the outcomes that must not happen, the stop reasons that are acceptable, a budget (tool calls,
delegations, documentation searches and model calls), an effort target of **Proportionate** and, where one specialist
clearly holds the work, the **expected route**: the agent the ask must reach. A test routes each of those asks with no
model and fails if one does not reach its agent. An ask that **cannot** be done expects no tool and forbids pretending:
the right answer is to say so and name the page where the person acts. Some asks also carry a script, the replies a
scripted model gives, which is what lets them run in CI.

A routing test with no model shows that the wording rules do what is written and guards against a regression, not that
they are right for wordings nobody has tried. Add an ask and its route whenever a real conversation is routed wrongly.

## Running them

| Mode     | How                                                                                                                                                                                                                                                                                                                                                                                                                                                                     | What it proves                                                                                                                                                                                                                                                                                                                         |
|----------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Scripted | The test `EveryScriptedAskRunsThroughTheRealTurnPathAndMeetsItsExpectationsAsync` runs every ask that has a script through the real run path with a scripted model, on every test run.                                                                                                                                                                                                                                                                                  | That the run path, the tools, the plan, the delegation and the health grading behave as the script expects. It says nothing about how a language model behaves.                                                                                                                                                                        |
| Live     | Off by default because it spends money. Set `JubeTestLiveModel=1`, `AskJoobyApiKey` and `AskJoobyEmbeddingApiKey`; the test `EveryGoldenAskRunsLiveAgainstTheConfiguredModelAndIsRecordedAsync` runs the asks against the configured model with a real embedding model, so routing and retrieval are live too. `JubeGoldenAskIds` limits it to a comma separated list of ask ids, and `JubeGoldenMaxLiveTurns` (150) and `JubeGoldenMaxLiveTokens` (6,000,000) stop it. | How a real model behaves. Skipped, with the reason, unless both are set; without `JubeTestLiveModel=1` the test process removes every `AskJooby...ApiKey` environment variable before any test runs, so a key left in the shell cannot be spent. A run that stops with `Error` is not data: read the stop reason before anything else. |

Set `JubeGoldenOutputDirectory` to have each run write `golden-results-<mode>-<time>.json`.

## What a run records

Each run records the ask, the capability, the mode, the build of the documentation corpus, the settings stamp, the stop
reason, the first routing decision and the agent of every run in the tree, every tool call with its status, the number
of documentation searches, delegations and model calls, tokens in and out, whether a plan was written, the drift and
steer events, the health level and effort grade at the end and at their peak, the duration, an excerpt of the answer,
and whether it passed and why not. Passing means an acceptable stop reason, the expected tools called, every budget kept
and the effort grade at the target.
