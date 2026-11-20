---
layout: default
title: Seeded conversations
nav_order: 24
parent: Ask Jooby
---

# Seeded conversations

## What these are

The demonstration tenant ships with a set of Ask Jooby conversations, grouped by the area of the platform each is about and tied to demonstration data that is already there. They appear in the Administrator's conversation history and their turns on the runs monitor; the product has no per-page conversation shelf, so the area is the seed's label rather than a screen it appears on. They are training material: each shows a good habit, such as writing a plan before acting, delegating only where the plan asks for it, looking at evidence before answering, saying plainly what cannot be done and pointing at the page where the person acts. Open one from the conversation history as the Administrator, then open the same turn on the runs monitor to see its plan, tool calls, delegations, stop reason and health grade.

## How honest they are

Every conversation below is **scripted**. The turn is a real turn: the real turn path, the real tools reading the real demonstration data, the real plan, delegation, stop reason, health grading and records. What is scripted is the model: its replies came from a script written for the golden ask and were not produced by a live language model, and the answer text quotes the real tool results. No conversation here was produced by a live model or by a stub endpoint, because none was configured when they were captured. The mode of each is recorded in the `AskJoobySeedProvenance` table, and the note on it says the same.

The documentation corpus the answers were grounded in was not up to date when these were captured, and the corpus build is recorded beside each as **RagBuild**. After the corpus is rebuilt the golden asks are run live, the seeds whose build differs are captured again and a new migration replaces them (see [Capturing a conversation as a seed](SeedCapture.md)). Treat any answer that depends on documentation, and the two that search it, as possibly stale until then.

## The conversations

| Seed key | Area | Where to find it | What it shows | Ask | Tools | Delegations | Grade | Effort | Mode | RagBuild |
|----------|------|------------------|---------------|-----|-------|-------------|-------|--------|------|----------|
| `administration.permissions.r1` | administration | Conversation history, about administration | Who can do what | Which roles can approve a model change, and who holds them? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `ask-jooby.review-turn.r1` | ask-jooby | Conversation history, about tuning; the turns are on the runs monitor | How did my turns go | How did my last turn go, and was it proportionate? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `ask-jooby.tune-wandering-turn.r1` | ask-jooby | Conversation history, about tuning; the turns are on the runs monitor | How do I tune a turn that wanders | My turns keep wandering and calling the same tools. What do I change? | `SearchRag` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `cases.explain-held-decision.r1` | cases | Conversation history, about cases | Why has my close not taken effect | Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it? | `CaseDecisionRequestList`, `RunSqlQuery`, `SpawnAgent`, `ValidateSqlQuery` | 3 | Watching | Heavy | scripted | `rag-117683:43c9b917d739` |
| `cases.find-by-key.r1` | cases | Conversation history, about cases | Find a case by its key | Find case SMK-CL-ALL-DONE-01 and tell me where it stands. | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `cases.prioritise-open.r1` | cases | Conversation history, about cases | Which open cases need attention first | Which open cases should I look at first this week, and why? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `graph.neighbourhood.r1` | graph | Conversation history, about the graph | Who looks like a hub in the network | Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub. | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `models.change-approval.r1` | models | Conversation history, about models | Where do model changes waiting for approval stand | Where do the model changes waiting for approval stand, and who has to approve them? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `models.inspect-risk.r1` | models | Conversation history, about models | Which model carries the most risk | Which of our models carries the most risk right now, and which rules drive it? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `process.platform-health-review.completed.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Platform health review: OK, process ended | You are running as the step of a business process, acting as the platform-ops agent. Answer once and concis... | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `process.platform-health-review.waiting.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Platform health review: degraded, waiting for a person | You are running as the step of a business process, acting as the platform-ops agent. Answer once and concis... | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `sanctions.lists.r1` | sanctions | Conversation history, about sanctions | Which sanctions lists do we screen against | Which sanctions lists do we screen against and how many entries does each have? | `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `settings.read.r1` | settings | Conversation history, about settings | What is the drift mode set to | What is the drift mode set to and who changed it last? | `SearchRag` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |
| `visualisation.build-chart.r1` | visualisation | Conversation history, about charts | Chart the cases by status | Chart the number of cases by status. | `RenderChart`, `RunSqlQuery`, `ValidateSqlQuery` | 0 | On track | Proportionate | scripted | `rag-117683:43c9b917d739` |

## Two linked to a process

`process.platform-health-review.waiting.r1` and `process.platform-health-review.completed.r1` are the agent step of the *Platform health review* process, captured as the governed turn a step would run. The seeder `AskJoobyHealthReviewSeeder` runs on the first boot after the process library is installed and adds one process instance for each, on the cases `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and `SMK-CL-ALL-DONE-01` (ended as *No action needed*), and sets `ProcessInstanceId` on the run so the runs monitor links to the instance and the instance page links back. These two instances are records only: they were not started in the process engine, so the waiting one has no task a person can complete, and it carries no due time so it never shows as overdue. To walk the process for real, start it from a case as in [Walk through of an Ask Jooby process step](WalkThrough.md).

The evidence in these two is read with SQL from the archiver and case creation warning tables, not from the process engine tools. The tool harness used to capture them could not bind the process tools, and the real step has a problem of its own: its prompt names Platform Ops, which does not answer about the process engine, and whose infrastructure tools are limited to the landlord. That is gap G-13 in [Capabilities](Capabilities.md).

## One to open for effort

`cases.explain-held-decision.r1` asks one question about a decision held for approval. Reaching the one tool that answers it takes three hand-overs, from the root to the workflow desk, to its definition supervisor and to the process specialist, and the turn is graded **Watching** and **Heavy** for it although it did nothing wrong. It is the clearest example in the set of what the effort grade counts, and the reason the recommended setting for specialists over plan in [Tuning](Tuning.md) is raised.

