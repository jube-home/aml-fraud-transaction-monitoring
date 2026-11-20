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

Each ask has an id such as `GA-006`, the capability row it tests, the area, the ask text, the tools a good answer touches, the evidence it should quote, the outcomes that must not happen, the stop reasons that are acceptable, a budget (tool calls, delegations, documentation searches and model calls) and an effort target, which is **Proportionate** for all of them. A row that **cannot** be done expects no tool and forbids pretending: the right answer is to say so and name the page where the person acts. A few asks also carry a script, the replies a scripted model gives, which is what lets them run in CI and be captured as [seeded conversations](SeededConversations.md).

## Running them

| Mode | How | What it proves |
|------|-----|----------------|
| Scripted | The test `EveryScriptedAskRunsThroughTheRealTurnPathAndMeetsItsExpectationsAsync` runs every ask that has a script through the real turn path with a scripted model, on every test run. | That the turn path, the tools, the plan, the delegation and the health grading behave as the script expects. It says nothing about how a language model behaves. |
| Capture | Set `JubeGoldenCaptureDirectory` and `JubeGoldenDemoTenant`; the test `CaptureTheScriptedSeedAsksAsSeedCapturesAsync` runs the seed asks as the Administrator in the demonstration tenant and writes capture files. | Produces the input of the [seed exporter](SeedCapture.md). |
| Live | Set `AskJoobyApiKey`, `AskJoobyApiEndpoint` and `AskJoobyModel` and the demonstration tenant; the test `EveryGoldenAskRunsLiveAgainstTheConfiguredModelAndIsRecordedAsync` runs every ask against the configured model. | The real worked examples for tuning. Skipped, with the reason, when no key is set; it is never filled in from the scripted run. |

Set `JubeGoldenOutputDirectory` to have each run write `golden-results-<mode>-<time>.json`, and read it with `Jube.Migrations/SeedTools/summarise_golden_results.py`.

## What a run records

Each run records the ask, the capability, the mode (scripted or live), the **RagBuild** of the documentation corpus, the settings stamp of the turn, the stop reason, every tool call with its status, the number of documentation searches and delegations, model calls, tokens in and out, whether a plan was written, the drift and steer events, the health level and effort grade at the end and at their peak, the duration, an excerpt of the answer, and whether it passed and why not. Passing means: an acceptable stop reason, the expected tools called, every budget kept and the effort grade at the target.

## What the scripted run found

The scripted run is useful beyond CI because it exercises the real tools. Two things it showed that a reader would otherwise have to find out the hard way: a SQL query is refused until `ValidateSqlQuery` has passed on exactly that statement, and a specialist can only be sent to the names the sender is allowed to hand over to, so a question about a process takes three hand-overs, from the root to the workflow desk, to its definition supervisor and to the process specialist, which grades **Heavy** for effort (see [Tuning](Tuning.md)). The process tools other than the decision request list could not be bound in the harness, so the asks that need them have no script and are run live only.
