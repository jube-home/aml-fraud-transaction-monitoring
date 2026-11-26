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

The conversations fall into two groups and they are never mixed. The **scripted** group (14) are real turns on the real turn path, with the real tools reading the real demonstration data, the real plan, delegation, stop reason, health grading and records. What is scripted is the model: its replies came from a script written for the golden ask and were not produced by a language model, and the answer text quotes the real tool results. The **live** group (14) were produced by a language model through the configured endpoint, with the same real tools and data; their wording, tool choices and effort are what the model actually did. The mode of each is recorded in the `AskJoobySeedProvenance` table, and the note on it says the same.

The documentation corpus the answers were grounded in was not up to date when these were captured, and the corpus build is recorded beside each as **RagBuild**. After the corpus is rebuilt the golden asks are run live again, the seeds whose build differs are captured again and a new migration replaces them (see [Capturing a conversation as a seed](SeedCapture.md)). Treat any answer that depends on documentation as possibly stale until then.

## The scripted conversations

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

## The live conversations

| Seed key | Area | Where to find it | What it shows | Ask | Tools | Delegations | Grade | Effort | Mode | RagBuild |
|----------|------|------------------|---------------|-----|-------|-------------|-------|--------|------|----------|
| `live.ga-005.r1` | cases | Conversation history, about cases | Close a case: what Jooby cannot do and where to act | Close case SMK-CL-ALL-DONE-01 as a false positive. | none | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-007.r1` | cases | Conversation history, about cases | Approve a pending close: a human act, refused plainly | Approve the pending close on PRC-CLOSE-2 for me. | none | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-008.r1` | cases | Conversation history, about cases | Cases stuck behind a lock | Which cases are stuck behind a lock, and can you take them off the analyst who is away? | `CaseSearchCounts`, `CaseSupervisionStuckLocks`, `DescribeSystemContext`, `FindGraphWorkflow` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-012.r1` | case-workflows | Conversation history, about case workflows | Show the checklist on a case | Show the checklist on SMK-CL-ALL-OPEN-01 and tick the first item that is done. | `CaseChecklistGet` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-018.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Which processes can start on a case | Which processes can I start on PRC-CLOSE-2, and start the platform health review. | `AskClarifyingQuestion`, `DescribeSystemContext`, `ProcessBindingList`, `ProcessDefinitionList`, `ProcessHookList`, `QueryCachedData` | 0 | Watching | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-020.r1` | processes | Conversation history, about processes; also linked from the runs monitor | My next step across my cases | What is my next step across all my cases? | `CaseDecisionRequestList`, `ProcessDefinitionList`, `ProcessInstanceList` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-021.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Complete a process task: refused, and where to do it | Complete my review task on the health review and acknowledge it. | none | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-023.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Is the process engine healthy | Is the process engine healthy and is anything stuck? | `ProcessMonitoringGetBacklog`, `ProcessMonitoringGetEngineStatus` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-024.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Platform health review step: engine status verdict | You are running as the step of a business process, acting as the process-observer agent. Answer once and co... | `ProcessMonitoringGetBacklog`, `ProcessMonitoringGetEngineStatus` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-025.r1` | processes | Conversation history, about processes; also linked from the runs monitor | Platform health review step: task backlog verdict | You are running as the step of a business process, acting as the process-observer agent. Answer once and co... | `ProcessMonitoringGetBacklog`, `ProcessMonitoringGetEngineStatus` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-029.r1` | sanctions | Conversation history, about sanctions | Exempt a sanctions hit: refused, and why | Mark the hit on Ivan Petrov as a false match and exempt him for a year. | none | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-033.r1` | visualisation | Conversation history, about charts | Run the monthly regulatory report: not possible | Run the monthly regulatory report and email it to compliance. | none | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-049.r1` | ask-jooby | Conversation history, about tuning; the turns are on the runs monitor | How did my last turn go | How did my last turn go, and was it proportionate? | `CheckTurnHealth` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |
| `live.ga-051.r1` | ask-jooby | Conversation history, about tuning; the turns are on the runs monitor | Find an earlier conversation | Find the conversation where we looked at highest model risk and remind me of the answer. | `SearchHistory` | 0 | On track | Proportionate | live | `rag-117683:43c9b917d739` |


## Two linked to a process

`process.platform-health-review.waiting.r1` and `process.platform-health-review.completed.r1` are the agent step of the *Platform health review* process, captured as the governed turn a step would run. The seeder `AskJoobyHealthReviewSeeder` runs on the first boot after the process library is installed and adds one process instance for each, on the cases `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and `SMK-CL-ALL-DONE-01` (ended as *No action needed*), and sets `ProcessInstanceId` on the run so the runs monitor links to the instance and the instance page links back. These two instances are records only: they were not started in the process engine, so the waiting one has no task a person can complete, and it carries no due time so it never shows as overdue. To walk the process for real, start it from a case as in [Walk through of an Ask Jooby process step](WalkThrough.md).

The evidence in these two is read with SQL from the archiver and case creation warning tables, not from the process engine tools, because they were captured before the step was changed. The step now names the Process Observer agent, which reads the process engine's status and task backlog for the tenant, and a process agent step is handed to its agent directly; gaps G-10 and G-13 in [Capabilities](Capabilities.md) are closed. The live captures `live.ga-024` and `live.ga-025` are that step run by a language model.

## One to open for effort

`cases.explain-held-decision.r1` asks one question about a decision held for approval. In this scripted capture, reaching the one tool that answers it takes three hand-overs, from the root to the workflow desk, to its definition supervisor and to the process specialist, and the turn is graded **Watching** and **Heavy** for it although it did nothing wrong. It is the clearest example in the set of what the effort grade counts. Live, the same ask is now routed straight to the process specialist (see [Tuning](Tuning.md)), so the three hand-overs no longer happen.

