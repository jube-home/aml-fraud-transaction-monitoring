---
layout: default
title: Tuning
nav_order: 27
parent: Ask Jooby
---

# Tuning a turn from the golden asks

## The situation

The owner's observation is that Ask Jooby nearly always reaches the right answer but spends far too much on the way: documentation searched again and again, tools called after there was enough to answer, and specialists sent out for a question that needed none. This page says what has been measured so far, what has not, and which settings to change and why. Read it as a method with a first set of provisional numbers, not as final advice.

## What has and has not been measured

**No live model was configured when this was written**, so the golden asks have not been run live and nothing below is a measurement of a language model. The only runs are the scripted ones: real turns on the real turn path with scripted replies. They measure the structure of a turn (how many hand-overs a question needs, what the tools cost, what the health grade counts), which does not depend on the model, and nothing else. Every figure about how much a live model wastes is still to be collected, and the way to collect it is ready: set `AskJoobyApiKey`, `AskJoobyApiEndpoint` and `AskJoobyModel`, run the golden asks live (see [Golden asks](GoldenAsks.md)), then run `Jube.Migrations/SeedTools/summarise_golden_results.py` on the results and `Jube.Migrations/SeedTools/tuning_report.sql` on the database. Gap G-11 in [Capabilities](Capabilities.md) tracks it.

The documentation corpus used for retrieval was not up to date either, and the build is recorded with each run, so a live run made before the corpus is rebuilt will understate how well documentation searches pay.

## Observed so far

The fourteen scripted golden asks that run in CI, on corpus build `rag-117683:43c9b917d739`:

| Measure | min | median | p90 | max |
|---------|-----|--------|-----|-----|
| tool calls | 1 | 2 | 3 | 6 |
| documentation searches | 0 | 0 | 1 | 1 |
| delegations | 0 | 0 | 0 | 3 |
| model calls | 3 | 4 | 5 | 11 |

Stop reason: all fourteen Completed. Health level: thirteen On track, one Watching. Effort: thirteen Proportionate and one Heavy. A plan was written in every one. No drift, steer, wrap up or replan event fired, which is expected of a script that never wanders. The scripted asks use between one and three tool calls for a lookup, which is the floor a live run is measured against: validating a SQL statement and running it are two calls by design.

### Heavy and Extreme turns, flagged

| Turn | Where | Signals | Why it matters |
|------|-------|---------|----------------|
| `GA-006` explain a held decision (scripted) | golden asks, seed `cases.explain-held-decision.r1` | Watching, Heavy. Six tool calls, three delegations to answer with one read. The grade counts two specialists more than the plan has steps for. | A question about a process cannot be answered without three hand-overs, root to workflow desk to definition supervisor to the process specialist, because the hierarchy puts supervisors between a domain and its leaves. The cost is structural, not the model wandering, and the grade as set punishes it. |
| `ASKHEAVY` demonstration turn | seeded on the runs monitor | Heavy. Eleven tool calls, seven of them documentation searches, no specialist. | The shape the owner describes: seven searches of the same topic where one or two would do. |
| `ASKEXTREME` demonstration turn | seeded on the runs monitor | Extreme, Watching. Twenty three tool calls, fourteen of them documentation searches and nine of them specialists sent out. | The extreme case: every measure over its threshold at once. |

The last two are demonstration rows written by a migration, not observed turns, and are listed as the examples to open.

## Settings, with evidence

Nothing here has been changed in the code or the catalogue. Each recommendation names the evidence and whether it is measured or derived, so it can be overturned by live data.

| Setting | Default | Recommended | Evidence | Status |
|---------|---------|-------------|----------|--------|
| `AskJoobyEffortHeavySpawnsOverPlan` | 2 | **3** | A one-step question that has to pass through three hand-overs (`GA-006`) is graded Heavy at 2 and Proportionate at 3, while a turn that sends two more specialists than it planned for, the wandering case, stays Proportionate until a fourth. | Measured on a scripted turn, and structural, so it holds whatever the model. Change it first. |
| `AskJoobyEffortHeavyRagSearches` | 6 | **4**, then lower | The golden budget for a how-do-I answer is two searches and the scripted median is zero. Four is twice the budget. The demonstration Heavy turn makes seven. | Derived from budgets. Confirm on live runs of the six documentation asks. |
| `AskJoobyEffortHeavyToolCalls` | 15 | **10** | Golden budgets are four to seven tool calls and the scripted maximum is six, including validation. Ten is above any ask that is meant to be a lookup. | Derived from budgets. Confirm live. |
| `AskJoobyEffortHeavyDelegations` | 4 | keep 4 | The deepest scripted chain is three. | Measured on one chain, so low confidence. |
| `AskJoobyEffortHeavyCallsAfterEvidence` | 6 | keep, then lower to 3 | The complaint is calls after the answer was already there, and this is the measure that names it, but a scripted turn never makes one. | No data. Collect live first. |
| `AskJoobyEffortExtremeMultiplier` | 2.0 | keep | Nothing contradicts it. | No data. |
| `AskJoobyDriftMode` | Observe | keep Observe | Steer and Enforce are to be turned on only with labelled data and no live asks are labelled. | Held back on purpose. |
| `AskJoobyHealthWatchPercent`, `AskJoobyHealthOffTrackPercent` | 60, 90 | keep | Every scripted turn stayed far below both. | No data. |
| Relevance floor, on-task yes rate, plan mode, anchor frequency, delegation caps, compaction window | as shipped | keep | A scripted model never gives an irrelevant passage, an off-ask answer or a long conversation, so none of these is exercised. | No data. Read them from the report below after a live run. |

## The turn the owner describes

If live runs bear out the owner's observation, expect the effort grade to say it in this order: documentation searches first, calls after evidence second, specialists over plan third. The settings above are ordered the same way. Until then the one change that is justified without a live model is the first row, because it removes a false Heavy that the structure of the hierarchy causes.

## Re-running it

`Jube.Migrations/SeedTools/tuning_report.sql` reads the root turns of the last thirty days and prints, for tool calls, documentation searches, delegations and tokens in, the minimum, median, 90th percentile and maximum; the peak effort and level counts; the stop reasons; the counts of anchors, steers, drift events, wrap ups, replans and flags; the on-task verdicts; and the settings stamps in force. It excludes the seeded conversations so that they do not skew a real tenant's numbers. For the golden asks themselves use `Jube.Migrations/SeedTools/summarise_golden_results.py` on the results files.

The method for each threshold is the one on [Turn health](TurnHealth.html) and [Staying on trail](StayingOnTrail.html): take the turns that were right, read the 95th percentile of the measure, set the heavy threshold just above it, and change one setting at a time.
