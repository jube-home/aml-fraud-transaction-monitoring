---
layout: default
title: Scenarios
nav_order: 5
has_children: true
parent: Processes
grand_parent: Models
---

# Scenarios

The demonstration scenarios are the training for processes. Each page takes one worked example, says what the demonstration data holds for it and under which key, walks through it as the people who would do it, and says what to look at afterwards and how to start again. Every scenario works on a fresh Docker quickstart and arrives on an existing database by itself, because the demonstration seed runs from the process catalogue service every two minutes and only ever adds what is missing.

The demonstration cases are in the *Detailed Account Financial Transactions Cases* workflow of the demonstration model. Most sit in *Supervisor Review*; the `PRC-CLOSE` and `PRC-TWOREVIEW` cases sit in *Restricted* and the `PRC-REOPEN` cases, which are closed, in *Reported*. Find a case on the **Cases** page by searching for its case key.

| Scenario | What it teaches | Case key | Who signs in |
|----------|-----------------|------------|--------------|
| [Four eyes close](four-eyes-close/index.md) | A close that needs a second pair of eyes. | `PRC-CLOSE-1` | Administrator, Reviewer |
| [Reopen review](reopen-review/index.md) | Reopening a closed case is a decision too. | `PRC-REOPEN-1` | Administrator, Reviewer |
| [Request information and wait for the reply](request-information-reply/index.md) | A process that waits for the outside world. | `PRC-CLOSE-3` | Administrator |
| [Breach escalation](breach-escalation/index.md) | A task with a due time counted in working hours. | `PRC-CLOSE-4` | Administrator |
| [Two reviews then decide](two-reviews-then-decide/index.md) | A stronger check than four eyes: two different people other than the requester must approve, one after the other, before the action is applied. | `PRC-TWOREVIEW-1` | Supervisor, Administrator, Reviewer |
| [A model change approved by a process](model-change-approval/index.md) | The maker-checker approval of a change to a model, taken by a process. | `Detailed Account Financial Transactions` | Administrator, Reviewer |
| [Triage with a decision table](triage-with-a-decision-table/index.md) | A decision table inside a process. | `PRC-TRIAGE-1` | Administrator |
| [Offered processes per status](offered-processes-per-status/index.md) | Which processes a person may start by hand is decided by a designer for each status. | `PRC-CLOSE-2` | Administrator |
| [Platform health review](platform-health-review/index.md) | A process that asks an Ask Jooby agent a question and routes on its answer, with a start form that collects who to tell. | `PRC-CLOSE-2` | Administrator |
| [The supervisor's view of every process](supervisor-view/index.md) | How a supervisor sees all the work in flight. | `PRC-BACKLOG-1` | Supervisor |
| [Sanctions hit adjudication](sanctions-hit-adjudication/index.md) | A decision with a second look. | `PRC-SANCTIONS-1` | Analyst, Supervisor |
| [Source of funds request](source-of-funds-request/index.md) | Waiting for evidence that a case note delivers. | `PRC-FUNDS-1` | Analyst, Supervisor |
| [Enhanced due diligence](enhanced-due-diligence/index.md) | Three people and a possible exit. | `PRC-EDD-1` | Analyst, Supervisor, Administrator |
| [Adverse media and PEP review](adverse-media-and-pep-review/index.md) | A branch that depends on what is found. | `PRC-MEDIA-1` | Analyst, Supervisor |
| [Periodic KYC refresh](periodic-kyc-refresh/index.md) | A long wait with a chase. | `PRC-KYC-1` | Analyst, Supervisor |
| [Suspicious activity report filing](suspicious-activity-report-filing/index.md) | A loop and a deadline. | `PRC-SAR-1` | Analyst, Supervisor |
| [Card fraud confirmation with the customer](card-fraud-customer-confirmation/index.md) | A short, time-boxed call. | `PRC-CARD-1` | Analyst |
| [Chargeback handling](chargeback-handling/index.md) | A process that waits for an outside party and decides on what comes back. | `PRC-CHARGEBACK-1` | Analyst, Supervisor |
| [Dormant account reactivation](dormant-account-reactivation/index.md) | Verification before approval, and a different approver. | `PRC-DORMANT-1` | Analyst, Supervisor |
| [Model change control](model-change-control/index.md) | Two reviewers for a model change: a technical review and then a risk sign-off by a different person, both approving before the change is recorded as approved through the ordinary approval service. | `Detailed Account Financial Transactions` | Administrator, Reviewer |
| [Rule tuning approval](rule-tuning-approval/index.md) | Evidence, then a decision with three answers. | `PRC-TUNING-1` | Analyst, Supervisor |
| [Case QA sampling](case-qa-sampling/index.md) | Quality assurance as a process. | `PRC-QA-1` | Supervisor, Analyst |
| [Alert backlog escalation](alert-backlog-escalation/index.md) | An overdue task and an automatic escalation. | `PRC-BACKLOG-1` | Analyst, Supervisor |
| [Payment hold release or refusal](payment-hold-decision/index.md) | Once switched on, a payment held for review is released or refused only after two different people have looked at it. | `PRC-HOLD-1` | Supervisor, Administrator, Reviewer |
| [Form collects then routes](intake-form-routing/index.md) | A case form inside a process. | `PRC-INTAKE-1` | Analyst, Supervisor |
| [Automatic evidence snapshot](case-evidence-snapshot/index.md) | A process with no person in it. | `PRC-SNAPSHOT-1` | Administrator |
| [A case summary from the language model](language-model-case-summary/index.md) | One direct request to the language model, with an answer to branch on. | `PRC-SNAPSHOT-1` | Administrator |

A failed step, which would show an incident and teach the retry, is not in the demonstration data, as there is no honest way to produce one without breaking a tool or faking the engine's own state. The *Supervisor's view* page explains the filter and the **Retry** control instead.
