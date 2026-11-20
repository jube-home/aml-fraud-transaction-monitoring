---
layout: default
title: Walk throughs
nav_order: 6
has_children: true
parent: Processes
---

# Walk throughs

A walk through follows one process from the first button to the end, as the people who would do it, and says what each of them sees and when. The [scenarios](../Scenarios/index.md) hold the seeded data and the exact buttons for each worked example; the pages here explain what happens between the buttons, and record the result of walking every seeded process on a fresh installation.

| Walk through | What it explains |
|--------------|------------------|
| [A close that needs a second person](a-close-that-needs-a-second-person.md) | Two people, one request, and the screens that change by themselves. |
| [Waiting for a reply](waiting-for-a-reply.md) | How a reply from outside gets into a process, and what to do when nobody answers. |
| [Walk through of an Ask Jooby process step](../../AskJooby/WalkThrough.md) | A process that asks an agent, on the path where Ask Jooby answers and the path where it is unavailable. |

## How the walk was done

Every scenario was walked in a browser, one after another, on an installation migrated from nothing, with the process engine running and the demonstration data seeded, signing in as the people each page names. The walk read the scenario page and pressed what it said. It was run in a mode that never reloads a page, so a **Next step** card, a **Needs your action** row or a case link that did not appear by itself failed the step. The times below are the time the automated walk took, so a person works at a comparable or slower pace, and none of them took a minute for the walk of the steps themselves except where a note says otherwise.

## Every scenario

| Scenario | Process it runs | Path taken | Walk time | Result |
|----------|-----------------|------------|-----------|--------|
| [Supervisor's view](../Scenarios/supervisor-view/index.md) | several, read only | Reads every instance as `Supervisor` | 4 s | Reached the end of its page |
| [Automatic evidence snapshot](../Scenarios/case-evidence-snapshot/index.md) | `case-evidence-snapshot` | No person involved, ends at *Snapshot taken* | 10 s | Concluded |
| [Sanctions hit adjudication](../Scenarios/sanctions-hit-adjudication/index.md) | `sanctions-hit-adjudication` | Analyst adjudicates, Supervisor confirms | 21 s | Concluded |
| [Source of funds request](../Scenarios/source-of-funds-request/index.md) | `source-of-funds-request` | Request, reply by note, assessed as explained | 32 s | Concluded |
| [Enhanced due diligence](../Scenarios/enhanced-due-diligence/index.md) | `enhanced-due-diligence` | Three people, exit path | 23 s | Concluded |
| [Adverse media and PEP review](../Scenarios/adverse-media-and-pep-review/index.md) | `adverse-media-and-pep-review` | Serious finding, senior approval | 31 s | Concluded |
| [Periodic KYC refresh](../Scenarios/periodic-kyc-refresh/index.md) | `periodic-kyc-refresh` | Documents arrive by note, rating changed, re-rated | 58 s | Concluded; failed once in the first no-refresh pass, see below |
| [Suspicious activity report filing](../Scenarios/suspicious-activity-report-filing/index.md) | `suspicious-activity-report-filing` | Draft, approve, file | 35 s | Concluded |
| [Card fraud confirmation](../Scenarios/card-fraud-customer-confirmation/index.md) | `card-fraud-customer-confirmation` | Cardholder reached | 25 s | Concluded |
| [Chargeback handling](../Scenarios/chargeback-handling/index.md) | `chargeback-handling` | Dispute, evidence, reply by note, won | 35 s | Concluded |
| [Dormant account reactivation](../Scenarios/dormant-account-reactivation/index.md) | `dormant-account-reactivation` | Verified, approved | 25 s | Concluded |
| [Rule tuning approval](../Scenarios/rule-tuning-approval/index.md) | `rule-tuning-approval` | Evidence, decision, change | 34 s | Concluded |
| [Case QA sampling](../Scenarios/case-qa-sampling/index.md) | `case-qa-sampling` | Scored, passed | 29 s | Concluded |
| [Alert backlog escalation](../Scenarios/alert-backlog-escalation/index.md) | `alert-backlog-escalation` | Picked up | 3 s | Concluded; the thirty minute escalation was not walked |
| [Form collects then routes](../Scenarios/intake-form-routing/index.md) | `intake-form-routing` | Intake form, routine review | 24 s | Concluded |
| [Triage with a decision table](../Scenarios/triage-with-a-decision-table/index.md) | `triage-new-case`, `review_routing` | Routed by priority, reviewed | 33 s | Concluded |
| [Request information and wait for the reply](../Scenarios/request-information-reply/index.md) | `request-information` | Ask, reply by note, reply answers | 55 s | Concluded; failed once in the first no-refresh pass, see below |
| [Breach escalation](../Scenarios/breach-escalation/index.md) | `escalate-on-breach` | Reviewed | 31 s | Concluded |
| [Platform health review](../Scenarios/platform-health-review/index.md) | `platform-health-review` | Agent step, then review task | 6 s | Concluded on both Ask Jooby paths, see the [Ask Jooby walk through](../../AskJooby/WalkThrough.md) |
| [Four eyes close](../Scenarios/four-eyes-close/index.md) | `decision-review` | Administrator requests, Reviewer approves and rejects | 7 s | Concluded |
| [Reopen review](../Scenarios/reopen-review/index.md) | `decision-review` | Reopen requested and decided | 7 s | Concluded |
| [Two reviews then decide](../Scenarios/two-reviews-then-decide/index.md) | `decision-two-reviews` | Supervisor requests, Administrator then Reviewer approve | 10 s | Concluded |
| [Payment hold release or refusal](../Scenarios/payment-hold-decision/index.md) | `payment-hold-decision` | Two reviewers decide | 10 s | Concluded |
| [Offered processes per status](../Scenarios/offered-processes-per-status/index.md) | none started | Reads which processes each status offers | 2 s | Reached the end of its page |
| [A model change approved by a process](../Scenarios/model-change-approval/index.md) | `approval-review` | Model pages steps not automated | 1 s | Server side concluded by the process tests; page steps not walked |
| [Model change control](../Scenarios/model-change-control/index.md) | `model-change-control` | Model pages steps not automated | 1 s | Server side concluded by the process tests; page steps not walked |

## Every process in the library

All 24 processes of the library are exercised by the scenarios above; none is left without one.

| Process | Scenario that walks it | A way to reach the end in a demonstration | Branch that needs real time |
|---------|------------------------|-------------------------------------------|-----------------------------|
| `adverse-media-and-pep-review` | Adverse media and PEP review | Complete the three tasks | None |
| `alert-backlog-escalation` | Alert backlog escalation | Pick up the alert | Escalation after thirty minutes |
| `approval-review` | A model change approved by a process | Approve or reject the change | Seven days without a review |
| `card-fraud-customer-confirmation` | Card fraud confirmation | Record that the cardholder was reached | Two hours before trying the cardholder again |
| `case-evidence-snapshot` | Automatic evidence snapshot | Nobody acts | None |
| `case-qa-sampling` | Case QA sampling | Score the case | None |
| `chargeback-handling` | Chargeback handling | Add a note when the scheme answers | Fourteen days without a response |
| `decision-review` | Four eyes close, Reopen review | A second person approves or rejects | Seven days without a review |
| `decision-two-reviews` | Two reviews then decide | Two different people approve in turn | Seven days for each review |
| `dormant-account-reactivation` | Dormant account reactivation | Complete both tasks | None |
| `enhanced-due-diligence` | Enhanced due diligence | Complete the tasks | None |
| `escalate-on-breach` | Breach escalation | Review the breach | None |
| `intake-form-routing` | Form collects then routes | Complete the form and a review | None |
| `model-change-control` | Model change control | Technical review, then a different person signs off | Seven days for each review |
| `payment-hold-decision` | Payment hold release or refusal | Two different people decide | Eight hours for each review |
| `periodic-kyc-refresh` | Periodic KYC refresh | Add a note when the documents arrive | Fourteen days without documents |
| `platform-health-review` | Platform health review | Review the platform summary | Thirty minutes without a review |
| `request-information` | Request information and wait for the reply | Add a note when the reply arrives | Three days without a reply |
| `review_routing` | Triage with a decision table | A decision table, not a process, so nothing waits | None |
| `rule-tuning-approval` | Rule tuning approval | Complete the tasks | None |
| `sanctions-hit-adjudication` | Sanctions hit adjudication | Adjudicate and confirm | None |
| `source-of-funds-request` | Source of funds request | Add a note when the evidence arrives | Five days without evidence |
| `suspicious-activity-report-filing` | Suspicious activity report filing | Draft, approve, file | A two day filing deadline that escalates |
| `triage-new-case` | Triage with a decision table | Review in the queue the table names | None |

The branches that need real time are the processes' own protection against silence, so a demonstration finishes by the first way instead and the timer branch is shown by the diagram. They are not walked.

## People a path needs

Four eyes needs two people who hold the approving role, so a stack with one user cannot finish a close: the demonstration seeds `Administrator` and `Reviewer` for that reason, and a case page that has nobody left to approve says so instead of waiting. Two reviews need three: a requester and two reviewers, which is why the pages name `Supervisor`, `Administrator` and `Reviewer`. A seeded scenario case is used once; to repeat a scenario start the process by hand on the case again once the first instance has finished.

## What the walk found

- A process that waits for a reply from outside said only *Waiting for a reply*. It now says what to do: add a note to the case.
- In the first pass of the no-refresh walk the **Next step** card did not appear by itself after the reply in two of the three reply scenarios. The case page decided how often to look again from a value it had not known when it first asked, so the short interval for a process waiting for a reply never started. It now follows the state, and looks every four seconds while a reply is awaited. Verified by repeating the request information path 25 times on the fixed build with no failure, where the build before it failed about one run in twenty.
- A person reviewing an agent step could not see what the agent had said without opening the instance page. The **Next step** dialog now shows it.
- A turn started by a process could not be traced to the process from the runs monitor. It now links back.
