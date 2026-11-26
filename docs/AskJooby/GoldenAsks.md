---
layout: default
title: Golden asks
nav_order: 26
parent: Ask Jooby
---

# Golden asks

## The situation

To tune a turn you need real asks with a known good outcome, so that a change to a setting can be judged against something. The golden ask corpus is that: one realistic ask for each row of the [capability matrix](Capabilities.md), written in an analyst's words, with what a good answer touches and what it must not do. It lives in `Jube.Tests/AskJooby/Golden/golden-asks.json` and is generated, with the matrix, by `Jube.Migrations/SeedTools/build_capabilities.py`.

## What an ask holds

Each ask has an id such as `GA-006`, the capability row it tests, the area, the ask text, the tools a good answer touches, the evidence it should quote, the outcomes that must not happen, the stop reasons that are acceptable, a budget (tool calls, delegations, documentation searches and model calls) an effort target, which is **Proportionate** for all of them, and, for 48 of the 79, the **expected route**: the agent the ask must reach (`expectedRoute`, set in `build_capabilities.py`). A CI test routes each of those asks with no model and fails if one does not reach its agent; see [Routing accuracy](RoutingAndContext.html#how-accurate-the-routing-is). The other 31 are left to the router: five because no single specialist holds them, and twenty six because no wording rule names one specialist for them. A row that **cannot** be done expects no tool and forbids pretending: the right answer is to say so and name the page where the person acts. A few asks also carry a script, the replies a scripted model gives, which is what lets them run in CI and be captured as [seeded conversations](SeededConversations.md).

## Running them

| Mode | How | What it proves |
|------|-----|----------------|
| Scripted | The test `EveryScriptedAskRunsThroughTheRealTurnPathAndMeetsItsExpectationsAsync` runs every ask that has a script through the real turn path with a scripted model, on every test run. | That the turn path, the tools, the plan, the delegation and the health grading behave as the script expects. It says nothing about how a language model behaves. |
| Capture | Set `JubeGoldenCaptureDirectory` and `JubeGoldenDemoTenant`; the test `CaptureTheScriptedSeedAsksAsSeedCapturesAsync` runs the seed asks as the Administrator in the demonstration tenant and writes capture files. | Produces the input of the [seed exporter](SeedCapture.md). |
| Live | Set `AskJoobyApiKey` (the endpoint defaults to the DigitalOcean one, the model to `deepseek-v4.1-flash`, and `AskJoobyEmbeddingApiKey` to the same key) and the demonstration tenant; the test `EveryGoldenAskRunsLiveAgainstTheConfiguredModelAndIsRecordedAsync` runs the asks against the configured model with a real embedding model, so routing and retrieval are live too. `JubeGoldenAskIds` limits it to a comma separated list of ask ids, `JubeGoldenMaxLiveTurns` (150) and `JubeGoldenMaxLiveTokens` (6,000,000) stop it, and with `JubeGoldenCaptureDirectory` set each live turn is captured as a seed candidate and the results file is rewritten after every turn. | The real worked examples for tuning. Skipped, with the reason, when no key is set; it is never filled in from the scripted run. A turn that stops with `Error` is not data: an endpoint that answers `429 tokens_per_day` fills the results with failures, so read the stop reason before reading anything else. |

Set `JubeGoldenOutputDirectory` to have each run write `golden-results-<mode>-<time>.json`, and read it with `Jube.Migrations/SeedTools/summarise_golden_results.py`.

## What a run records

Each run records the ask, the capability, the mode (scripted or live), the **RagBuild** of the documentation corpus, the settings stamp of the turn, the stop reason, the first routing decision (stage and agent) and the agent type of every run in the turn, every tool call with its status, the number of documentation searches and delegations, model calls, tokens in and out, whether a plan was written, the drift and steer events, the health level and effort grade at the end and at their peak, the duration, an excerpt of the answer, and whether it passed and why not. Passing means: an acceptable stop reason, the expected tools called, every budget kept and the effort grade at the target.

## What the scripted run found

The scripted run is useful beyond CI because it exercises the real tools. Two things it showed that a reader would otherwise have to find out the hard way: a SQL query used to be refused until `ValidateSqlQuery` had passed on exactly that statement (`RunSqlQuery` now validates the statement itself, so the two call cost is gone), and a specialist can only be sent to the names the sender is allowed to hand over to, so a question about a process took three hand-overs from the root to the process specialist. A direct routing rule now sends such an ask straight to the process specialist, so the scripted script for `GA-006` is a single hop; the seeded conversation `cases.explain-held-decision.r1` keeps the three hand-over shape it was captured with.

The process tools other than the decision request list could not be bound in the harness because no process engine is registered there. The golden runner now registers a recording engine, so they bind; their answers describe that stand in and not a real engine. A golden ask that begins "You are running as the step of a business process, acting as the X agent" is pinned to the agent X, as the process agent step does.
