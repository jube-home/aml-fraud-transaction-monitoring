---
layout: default
title: Background Jobs
nav_order: 8
parent: How a Run Works
grand_parent: Ask Jooby
---

# Background jobs: waiting in one call

Several things the platform does take longer than a request should: training a model, reprocessing transactions, a backtest over millions of rows, tagging a journal, replaying the triage prompt. Each is a job. Starting one writes a record, a worker picks the record up, and the record carries the status, the progress and the result. A page reads that record every few seconds, which is right for a page.

For Ask Jooby that would be wasteful, because every look at a status is a step of the conversation. So a job that Ask Jooby starts is followed in one call: the specialist asks for the result and the call answers when the job has ended. The record is written all the same, and is the one the page shows.

## How it works

| Part | What happens |
|------|--------------|
| The record | Starting a job writes its record exactly as before, so the pages, the audit and the retention of each job are unchanged. |
| The wake | Starting a job wakes the worker on the node that took the request, so the job begins at once and does not wait for the worker's next look. A worker on another node finds the job on its own look, which is at most 5 seconds away. |
| The wait | The operation that reads the job takes a number of seconds to wait. It answers when the job has reached a final status or when the wait is over, whichever is first. |

A wait is at most 150 seconds. That is deliberate: nothing reaches the conversation while a call is waiting, and Ask Jooby stops a specialist that has gone quiet for longer than `AskJoobyRootIdleSeconds` (180 seconds by default). A job that outlasts the wait is returned as it stands, still pending or running. That is not a failure. The specialist waits once more or says that the job is running and how to find it, and the job carries on regardless of the conversation.

## The jobs

| Job | Started with | Read, with a wait, by | Final status |
|-----|--------------|-----------------------|--------------|
| First responder report | `FirstResponderInstanceStart` | `FirstResponderInstanceGet`, read again until the report has finished, usually within seconds, then `FirstResponderInstanceListResults`. For the state of the platform now, with nothing kept, `HealthGet` evaluates every check in the call instead. | 3 Succeeded, 4 Failed, 5 Cancelled; `FirstResponderInstanceCancel` stops a pending or running report |
| Model compatibility check or benchmark | `AskJoobyBenchmarkInstanceStart`, landlord only, with the egress confirmation | `AskJoobyBenchmarkInstanceGet` with `waitSeconds`, then `AskJoobyBenchmarkInstanceListProbeResults` or `AskJoobyBenchmarkInstanceSummary`; `AskJoobyBenchmarkInstanceCancel` stops it | Succeeded, Failed, Cancelled |
| AskJooby Analytics training run | Any `Submit…Training` tool | `GetAdvancedAnalyticsTrainingRunResult` and the result tool of each family; waits 120 seconds unless told otherwise. | Succeeded, Failed, Cancelled |
| Exhaustive Adaptation | `ExhaustiveSearchInstanceCreate` | `ExhaustiveSearchInstanceGet` with `waitSeconds` | 16 Finished, 17 Finished no class available, 19 Stopped |
| Reprocessing | `EntityAnalysisModelReprocessingRuleInstanceCreate` | `EntityAnalysisModelReprocessingRuleInstanceGet` with `waitSeconds` | 4 Completed, 5 Failed |
| Archive Keys history | The change that makes a field an Archive Key, once it is approved and every engine node has taken it up, which the job notices by itself; or `ArchiveKeyReindexRequest` for a field that is Indexed or Failed, which is for the platform owner only and wakes the job as `ArchiveKeyReindexJobs:Reindex` | `ArchiveKeyReindexGet` with `waitSeconds` | 4 Indexed, shown as History written on the page, 5 Failed (6 Retired when the field stops being an Archive Key) |
| Backtest | `EntityAnalysisModelBacktestSubmit` | `EntityAnalysisModelBacktestResult`; waits 120 seconds unless told otherwise. | Succeeded, Failed, Cancelled |
| Journal tagging | `CaseKeyJournalTagJobSubmit` | `CaseKeyJournalTagJobGet` with `waitSeconds` | Done, Failed, Cancelled |
| Case agent replay | `CaseAgentReplayStart` | `CaseAgentReplayGet` with `waitSeconds` | Completed, Failed |
| Sanctions file import | An upload on the Sanctions loader page; Ask Jooby cannot upload a file | `SanctionEntryImportGet` with `waitSeconds` | Succeeded, Failed |
| Exhaustive dataset upload | An upload in the Training dataset panel of the Exhaustive page; Ask Jooby cannot upload a file and holds no operation for datasets | The panel, which reads the upload once a second. The service read takes `waitSeconds` for a caller in the application. | Succeeded, Rejected, Failed |
| Preservation import preview, import and export | The Move tab of the Preservation page; Ask Jooby cannot start one and holds no operation for them, as they take a password and a file | The page, which reads the job with `waitSeconds` | Succeeded, Rejected, Failed, Cancelled |

An Exhaustive Adaptation, a reprocessing of a large archive and the writing of Archive Keys history over a large archive run for many minutes, sometimes hours, which no conversation holds open. For those the wait saves the dead time before the job starts and catches the short ones; a long one is reported as running.

The operations that read a job without a wait are unchanged. Reading a job with a wait of 0, which is the default wherever the operation is also a plain read, answers at once.

## What does not wait

An erasure waits for a second person to approve it and not for a worker, so there is nothing to wait for in a call. The model drift job runs on a schedule and is not started by anyone. The RAG corpus sync runs once, in the background, when a node with `EnableRagCorpusSync` on starts, and then ends; nothing starts it and nothing waits for it. Its progress is on the `RagHash` row and in the log, and is described on the [RAG Corpus start-up task](../RagCorpus/SyncTask/index.html) page. It also needs `EnableAskJooby` on, loads the corpus as it is without calling any embedding engine (the corpus is embedded at build time), and is the background job `RagCorpusSyncJobs:Sync` in the job counters that the First Responder reads.
