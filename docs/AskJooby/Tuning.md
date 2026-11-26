---
layout: default
title: Tuning
nav_order: 27
parent: Ask Jooby
---

# Tuning a turn from the golden asks

## The situation

The owner's observation is that Ask Jooby nearly always reaches an answer that reads right but spends far too much on the way: documentation searched again and again, tools called after there was enough to answer, and specialists, or a domain's own SQL, used for a question that needed one lookup. This page says what a live model actually did on the [golden asks](GoldenAsks.md), what was changed because of it, which settings to move, and what is still open. The numbers are real, from one model and one day, and they are not final advice: the documentation corpus was stale, the model is non deterministic, and the pass was cut short (see the next section).

## What was run, and what was not

A live pass was made on 2026-11-20 against the chat model `deepseek-v4.1-flash` through the default DigitalOcean endpoint, with the `bge-m3` embedding model for routing and retrieval, as the Administrator of the demonstration tenant on a clone of the demonstration database. Every tool was the real tool and read real demonstration data. The process engine was not running, so the process tools read a recording stand in for the engine (always healthy, nothing waiting): their routing and effort are real, the engine facts in their answers are not.

| Pass | Turns | What it was | Status |
|------|-------|-------------|--------|
| Baseline | 51 | Every golden ask except the two process step asks, before any change below. | Complete. |
| After the changes | 28 | The asks that were Heavy, Extreme or misrouted, plus the two process step asks, with the changes below. | Complete. |
| Final full pass | 53 | All asks with every change. | **Cut short.** After about three turns the endpoint answered every call with `HTTP 429 rate_limit_exceeded: tokens_per_day`. The 50 turns that failed are not data and are not used anywhere; three turns before the limit are. |

In all 132 turns were attempted and 82 returned a real answer. The model calls of those 82 used about 33.7 million input tokens and 0.3 million output tokens. The platform's own cost rows were zero for the later turns, so the cost was estimated from the rate the platform recorded on one early turn ($0.15 per million input tokens, $0.60 per million output): about **$5.2**. That is an estimate, not an invoice. The turns are marked **live** in the results and in the seeds and are kept apart from the scripted ones.

The documentation corpus was stale (`rag-117683:43c9b917d739`), so any figure about documentation searches may be inflated by the model not finding what it needs and searching again. The pass should be repeated after the corpus is rebuilt.

## What the live baseline shows

51 turns, before any change:

| Measure | min | median | p90 | p95 | max |
|---------|-----|--------|-----|-----|-----|
| tool calls | 0 | 6 | 48 | 87 | 112 |
| documentation searches | 0 | 0 | 3 | 15 | 38 |
| delegations | 0 | 0 | 1 | 3 | 6 |
| model calls | 1 | 5 | 28 | 53 | 64 |
| input tokens | 16 thousand | 130 thousand | 1.55 million | 1.72 million | 2.49 million |

Stop reasons: 50 Completed and one ToolCap. Health level: 39 On track, 6 Watching, 6 Off track. Effort: 43 Proportionate, 2 Heavy, 6 Extreme. A plan was written in 20 turns, and in 7 of the 8 Heavy or Extreme turns. Drift events fired but nothing was steered or enforced: 9 drift detected and 4 soft steers across the 51 turns.

Only 5 of the 51 turns met their golden expectations. That is mostly because the model rarely uses the dedicated tools the golden asks expect, not because the answers were wrong: the answers were not graded for correctness here, and a spot check found them plausible and often honest about what could not be done.

### Where the effort went

The turns that were Heavy or Extreme, and what the grade could not see:

| Turn | Graded | What happened |
|------|--------|---------------|
| `GA-004` add a note to a case | Extreme | 28 tool calls and 2.5 million input tokens, the single most expensive turn. Routed by the model to the case analyst domain, which wrote SQL itself, validating and running it in pairs, instead of using the case notes specialist's one tool. |
| `GA-001` find a case by key | Extreme | 16 tool calls, 15 model calls. The same shape: SQL in the domain, not the one lookup tool. |
| `GA-003` walk through a case's evidence | Extreme | 17 tool calls, again SQL in the domain. On the repeat it made **112** tool calls and hit the tool cap, on the same ask: the variation from run to run is as large as the effect of any single setting. |
| `GA-012`, `GA-026`, `GA-014`, `GA-031`, `GA-038` | Heavy or Extreme | SQL loops in a domain (`GA-012`, `GA-026`, `GA-031` with 87 calls), 15 documentation searches (`GA-014`). |
| `GA-052` how do I set up a four eyes approval | graded **Proportionate** | 48 tool calls, 38 documentation searches and 1.7 million input tokens. It looks like the worst turn of all and the grade did not see it. |
| `GA-047`, `GA-048`, `GA-015`, `GA-040`, `GA-022`, `GA-028`, `GA-041`, `GA-006`, `GA-013` | graded **Proportionate** | 20 to 112 tool calls each. |

**The effort grade was blind to nearly half of the turns.** (Changed on 2026-11-20: see the next paragraph.) A turn that called any graph workflow tool (`FindGraphWorkflow` and the like), or one of the training specialists, was exempted from drift and from the effort grade, because workflows and training runs legitimately take many steps. In the baseline 22 of 51 turns did that. Those 22 turns made 619 of the 867 tool calls and spent 73 percent of the input tokens, and only one of them was graded Heavy or worse. The deterministic measure the owner wanted shows on the chat and the runs monitor as "Proportionate" for the turns that cost the most. The owner decided that every turn is graded for effort. The exemption is gone for workflow and training turns alike; they are still exempt from the drift signals, which measure leaving the plan rather than spending, and a long training or workflow turn now shows as Heavy or Extreme at the same thresholds, which is the point. The test that pinned the exemption now pins the opposite, and the numbers on this page were measured under the old grade.

### Why the turns are heavy

In the order of what they cost:

1. **A domain does the leaf's work in SQL.** The router sent a question to a domain specialist, such as the case analyst, which holds no operations of its own and is meant to hand over to a leaf that holds the one right tool. In 16 baseline turns routed to the case analyst, and in many routed elsewhere, the model did not hand over: it listed tables, validated and ran SQL again and again, then previewed the rows. Delegation was rare (23 hand-overs in 51 turns). Reaching a leaf from the root costs up to three hand-overs, and the model avoids them.
2. **Every model call carries 16 to 36 thousand tokens of fixed prompt and tool schema.** A turn with one model call and no tools still reads 16 to 24 thousand input tokens. The average over the baseline was 36 thousand input tokens per model call. Each avoided call saves that much. No cached input tokens were reported, so prompt caching did not help on this endpoint.
3. **SQL was two calls.** Validating then running a statement is two tool calls and two model calls. 139 of the 867 baseline tool calls (16 percent) were `ValidateSqlQuery`.
4. **Documentation searches loop when the answer is not found.** 119 searches in 51 turns, but most were in four turns (38, 20, 15 and 11). The model rephrases the query and searches again, up to the hard cap of 64 per turn. A stale corpus makes this worse.
5. **The router is a model call.** 37 of 51 turns were routed by asking the model, 10 fell to the general agent by default and only 3 matched by similarity. Several were misrouted: process questions went to the case analyst (`GA-019`, `GA-020`) or the generalist (`GA-021`).

## What was changed, and what it did

Each change was made because of the live data above and then measured on the same asks.

| Change | Why | Measured effect |
|--------|-----|-----------------|
| **A process agent step is pinned to its agent.** `SendMessageAsync` takes a pinned agent type and the routing record says `Pinned` (stage 8). The process agent step passes the agent in its topic. A pin the person may not use, or an internal agent, is ignored. | Decision (2): the agent named by a step must not be inferred. Gap G-10. | The two live process step asks (`GA-024`, `GA-025`) were routed by `Pinned` to the process observer, took two tool calls and 36 thousand input tokens each and passed. |
| **The platform health review step names the Process Observer, with a tenant safe prompt.** The review now asks only about the process engine: whether it answers, the task backlog and oldest wait, the event queue and dead letters, and step outcomes. | Gap G-13. Platform Ops does not answer about the process engine and its infrastructure tools are landlord only, so a tenant run had almost nothing to read. Database, cache, log and container health are not part of the review. | Live, the step read `ProcessMonitoringGetEngineStatus` and `ProcessMonitoringGetBacklog` and began with `VERDICT: OK` as required. The engine facts came from the recording stand in. |
| **Direct routing rules** send an unmistakable ask straight to the leaf that holds its tools: process engine, process catalogue and instances, the health review, my next step, decision requests, case notes, a case by key, a case checklist, case journal evidence, locks, the case network, queue balance, the activation watcher and dashboards. | The router was a model call and the domain did not hand over. | The ten asks that matched (`GA-001`, `004`, `006`, `012`, `018` to `023`) fell from **5.47 million to 0.98 million input tokens in total, 82 percent less**. `GA-004` went from 28 tool calls and 2.49 million tokens to 2 calls and 46 thousand. `GA-001` Extreme became Proportionate with 5 calls. `GA-012` Heavy became 1 call. |
| **`RunSqlQuery` validates a statement itself** instead of refusing one that was not validated, and its instructions and the instructions of every agent say to go straight to it. `ValidateSqlQuery` stays, as an option. R scripts still validate first. | Decision (2), the cost of two calls. The same checks run before the statement is allowed, so the safety rule is unchanged: nothing runs unvalidated. | `ValidateSqlQuery` calls fell from 139 in the baseline to 4 in the 28 turn pass while `RunSqlQuery` was still used 142 times. |
| **The golden harness binds the process tools** by registering a recording engine. | The four process tools could not be bound in the harness. | See "The process tools" below. |

Together on the 26 asks run in both passes the input tokens fell from 15.7 to 10.1 million (35 percent less) and model calls from 404 to 341. That total is held up by run to run noise: `GA-003` alone went from 550 thousand to 2.3 million tokens between the passes, and `GA-047` from 1.7 to 2.5 million. The direct routed asks are the reliable result, because they take the model out of the decision.

The changes did not touch the asks routed by the model to a domain (models, rules, sanctions, visualisation, administration, observability), which are still the heaviest.

## The process tools in the harness

`ProcessDefinitionList`, `ProcessInstanceList`, `ProcessMonitoringGetEngineStatus` and `ProcessMonitoringGetBacklog` could not be bound in the harness because of a **harness gap, not a binding gap**. The service layer builds a tool only when the process engine is registered (`ProcessServiceRegistry`), and the app registers it at boot when the process feature is on. The test harness never did, so the tools were skipped as designed; an existing test pins that rule. With a recording engine registered the harness binds them: live turns called `ProcessDefinitionList`, `ProcessInstanceList`, `ProcessBindingList`, `ProcessMonitoringGetEngineStatus` and `ProcessMonitoringGetBacklog` without trouble.

## Settings, with evidence

The three recommended changes were applied on 2026-11-20 in the settings catalogue, the environment defaults and the documentation: `AskJoobyMaxSearchesPerTurn` 16, `AskJoobyEffortHeavyRagSearches` 4 and `AskJoobyEffortHeavyToolCalls` 10. A tenant or the landlord that set a value of its own keeps it; only the default moved. Each row says whether it rests on the live data.

| Setting | Default | Recommended | Evidence | Status |
|---------|---------|-------------|----------|--------|
| `AskJoobyMaxSearchesPerTurn` | 64, now **16** | 16 | In 51 turns only four made more than 6 documentation searches, and they made 38, 20, 15 and 11, all looping. Nothing useful happens after about 12. | Measured, on a stale corpus. Applied. |
| `AskJoobyEffortHeavyRagSearches` | 6, now **4** | 4 | p90 of searches is 3. Four sits just above it and is twice the budget of a how-do-I answer. | Measured. Applied. |
| `AskJoobyEffortHeavyToolCalls` | 15, now **10** | 10 | Of the ten asks that direct routing took to a leaf, eight used 0 to 7 tool calls (median 3) and two used 12 and 33. In the baseline 17 of 51 turns made 15 or more tool calls and 19 made 10 or more. Ten is the first value above the lookups that went right. | Measured on a small set. Applied. |
| `AskJoobyEffortHeavySpawnsOverPlan` | 2 | **keep 2** | The earlier recommendation of 3 rested on the three hand-over chain for process questions. Direct routing removes that chain, and live delegations were rare (3 or more in 3 of 51 turns), so there is no longer a reason to loosen it. | The earlier advice is withdrawn. |
| `AskJoobyEffortHeavyDelegations` | 4 | keep | Maximum seen 6, at or above 4 in one turn. | Low confidence. |
| `AskJoobyEffortHeavyCallsAfterEvidence` | 6 | keep | Not distinguishable from the other measures in the live turns. | No usable data. |
| `AskJoobyEffortExtremeMultiplier` | 2.0 | keep | Six Extreme turns had 16 to 87 tool calls, well past twice any threshold. | Measured. |
| `AskJoobyDriftMode` | Observe | **keep Observe** | There were 9 drift detected events and 4 soft steers across 51 turns, none acted on. Steer and Enforce need labelled turns, and a person has not yet labelled any live turn. | Held back on purpose. |
| `AskJoobyHealthWatchPercent`, `AskJoobyHealthOffTrackPercent` | 60, 90 | keep | Six turns were Off track: five were also graded Extreme and one (`GA-047`, 112 tool calls) was exempt from the effort grade. | Measured. |
| Relevance floor, on-task rate, anchor frequency, compaction window | as shipped | keep | Not exercised: turns were single and the corpus was stale. | No data. |
| Plan mode | as shipped | keep | A plan was written in 7 of 8 Heavy or Extreme turns and in 13 of 43 Proportionate ones, so planning does not by itself prevent waste. | Measured. |

## Backlog, ranked

The things that are not a cheap deterministic fix, in the order that would help most.

1. **Done 2026-11-20: the effort grade sees workflow and training turns.** Open: a tenant whose training turns are legitimately long has no separate threshold for them; it must raise the shared one.
2. **Make a domain hand over, or stop holding SQL.** The domains write their own SQL instead of delegating. Either remove the general SQL tools from a domain that has leaves with dedicated tools, or make the delegate tool the first reach in the instruction, and measure on the asks routed to the models, rules, sanctions, visualisation and administration domains, which have no direct rule yet.
3. **Done 2026-11-20 for the golden asks: direct routing covers models, rules, sanctions, visualisation, administration, observability and the case workflow definitions** (see "Routing accuracy" below). Open: words nobody has tried; a live measure after the corpus rebuild; running a declined turn again inside the same turn.
4. **Shrink the fixed prompt.** 16 to 36 thousand tokens a call is the largest cost per call. Look at which tool schemas every agent carries and whether prompt caching can be made to work on the endpoint (no cached tokens were reported).
5. **Cap documentation searches per agent, not only per turn.** After the corpus is rebuilt, check whether the loops go away.
6. **Done 2026-11-20: the cost rows.** See "The cost rows" below.
7. **Repeat the full live pass** after the corpus rebuild as one uninterrupted run, capture the good turns again as a new revision, and re-read this page.

## Routing accuracy

Routing is the first decision of a turn and every later turn inherits it, so it is measured on its own, without a model. Each golden ask can carry the agent it should reach (`expectedRoute`). A test in the CI category routes every one of them through the real router with a model that fails the test if it is called.

| Measure | Before | After |
|---------|--------|-------|
| Asks with an expected route | 48 of 53 | 48 of 53 |
| Routed to that agent by a wording rule, no model | 20 | 48 |
| Routed by a model or by similarity in the live baseline | 37 of 51 turns | 0 of the 48 |
| Captured by a wording rule although the corpus leaves them to the router | not measured | 0 of 5 |
| Two rules matching one ask with different answers | not measured | 0 |

The five asks that are deliberately not routed are the documentation how-to, turn health, the tuning advice and the two preservation asks: no one specialist holds them, so the generalist and its tools answer. The two Ask Jooby settings asks are sent to the generalist by a rule, because in the live check a model sent them to the model risk and the platform operations specialists.

This is **scripted**: the labels are the rule authors' own, so it shows the rules do what is written and guards against a regression, not that they are right for wordings nobody has tried.

**Live check (2026-11-20, mode live, `deepseek-v4.1-flash`, 13 turns, 2.8 million input tokens, about $0.43).** The six asks with a route that were run (`GA-013`, `027`, `030`, `040`, `047`, `053`) were each routed by a wording rule to the expected agent with no routing model call. Of the asks left to the router, a model chose model risk for the drift mode question (`GA-043`) and platform operations for the set drift mode question (`GA-044`), both wrong, which is why a rule now sends them to the generalist; it chose the case workflow specialist for the four eyes how-to (`GA-052`, 3 tool calls, 62 thousand tokens), which is plausible; and the rest went to the generalist by default. A rule that names a domain is not cheap when the domain then works alone: `GA-040` (roles) reached the access administration domain in no time but then made 51 tool calls and 1.2 million tokens, and `GA-030` (a chart) 20 calls and 0.64 million. Naming the leaf, and stopping domains from writing SQL, are still the next savings.

The safeguards for a route that is wrong anyway (a guess never sticks, a clearly closer subject wins, a decline is not repeated, a model's choice is cross checked and the stage is named in turn health and on the chat) are described on [Routing and context](RoutingAndContext.html#when-a-route-goes-wrong).

## The cost rows

The platform's turn cost rows (`AskJoobyTurnCost`) looked zero for later live turns. Reading the rows captured from the live pass showed the tokens were never zero: `InputTokens`, `OutputTokens` and `ChatCost` matched the model call rows exactly. What was empty was `TotalCost`, and only on turns that searched the documentation. A search embeds its query and the embedding call is priced from a band for the embedding endpoint kind; the pricing migration seeded chat bands only. With no embedding band the pricing of that call returns "no rate", and the total, which is deliberately not shown as a partial figure, is null. Turns that did not search had a total; turns that did had none, and a script that read null as zero saw "zero cost". It is not new: the missing band dates from the migration that created the cost tables (the original Ask Jooby commit), and it appeared "later" in the pass because the first turns were direct lookups and the later, heavier ones searched.

It is fixed by a new migration that seeds an embedding band (all week, a default of $0.01 per million tokens, editable on the fee table, only when no embedding band exists) and a test that every moment of the week has an embedding rate. The default rate is a placeholder to be set from the provider's price list. Checked live the same day: of 13 turns, the 7 that searched the documentation (embedding input tokens above zero) all have a total cost, for example `GA-040` with a chat cost of $0.186, an embedding cost of $0.0000015 and a total of $0.186, where before the fix the same kind of turn had none. The embedding calls the router makes to choose a specialist are not recorded as embedding calls at all, so they are not priced; that cost is tiny but is not in the total.

## Re-running it

`Jube.Migrations/SeedTools/tuning_report.sql` reads the root turns of the last thirty days and prints, for tool calls, documentation searches, delegations and tokens in, the minimum, median, 90th percentile and maximum; the peak effort and level counts; the stop reasons; the counts of anchors, steers, drift events, wrap ups, replans and flags; the on-task verdicts; and the settings stamps in force. It excludes the seeded conversations so that they do not skew a real tenant's numbers. For the golden asks themselves use `Jube.Migrations/SeedTools/summarise_golden_results.py` on the results files. See [Golden asks](GoldenAsks.md) for how to run them live and cap the spend.

The method for each threshold is the one on [Turn health](TurnHealth.html) and [Staying on trail](StayingOnTrail.html): take the turns that were right, read the 95th percentile of the measure, set the heavy threshold just above it, and change one setting at a time.
