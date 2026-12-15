---
layout: default
title: Walkthroughs
nav_order: 6
has_children: true
parent: Processes
grand_parent: Models
---

# Walk throughs

A walk through follows one process from the first button to the end, as the people who would do it, and says what each
of them sees and when. The [scenarios](../Scenarios/index.md) hold the demonstration data and the exact buttons for each
worked example; the pages here explain what happens between the buttons.

| Walk through                                                                           | What it explains                                                                                        |
|----------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------|
| [A close that needs a second person](a-close-that-needs-a-second-person/index.md)      | Two people, one request, and the screens that change by themselves.                                     |
| [Waiting for a reply](waiting-for-a-reply/index.md)                                    | How a reply from outside gets into a process, and what to do when nobody answers.                       |
| [Walk through of an Ask Jooby process step](../../../../AskJooby/Using/WalkThrough.md) | A process that asks an agent, on the path where Ask Jooby answers and the path where it is unavailable. |

## Every process in the library

Every process of the library is exercised by a scenario.

| Process                             | Scenario that walks it                     | A way to reach the end in a demonstration           | Branch that needs real time                  |
|-------------------------------------|--------------------------------------------|-----------------------------------------------------|----------------------------------------------|
| `adverse-media-and-pep-review`      | Adverse media and PEP review               | Complete the three tasks                            | None                                         |
| `alert-backlog-escalation`          | Alert backlog escalation                   | Pick up the alert                                   | Escalation after thirty minutes              |
| `approval-review`                   | A model change approved by a process       | Approve or reject the change                        | Seven days without a review                  |
| `card-fraud-customer-confirmation`  | Card fraud confirmation                    | Record that the cardholder was reached              | Two hours before trying the cardholder again |
| `case-evidence-snapshot`            | Automatic evidence snapshot                | Nobody acts                                         | None                                         |
| `case-qa-sampling`                  | Case QA sampling                           | Score the case                                      | None                                         |
| `chargeback-handling`               | Chargeback handling                        | Add a note when the scheme answers                  | Fourteen days without a response             |
| `decision-review`                   | Four eyes close, Reopen review             | A second person approves or rejects                 | Seven days without a review                  |
| `decision-two-reviews`              | Two reviews then decide                    | Two different people approve in turn                | Seven days for each review                   |
| `dormant-account-reactivation`      | Dormant account reactivation               | Complete both tasks                                 | None                                         |
| `enhanced-due-diligence`            | Enhanced due diligence                     | Complete the tasks                                  | None                                         |
| `escalate-on-breach`                | Breach escalation                          | Review the breach                                   | None                                         |
| `intake-form-routing`               | Form collects then routes                  | Complete the form and a review                      | None                                         |
| `model-change-control`              | Model change control                       | Technical review, then a different person signs off | Seven days for each review                   |
| `payment-hold-decision`             | Payment hold release or refusal            | Two different people decide                         | Eight hours for each review                  |
| `periodic-kyc-refresh`              | Periodic KYC refresh                       | Add a note when the documents arrive                | Fourteen days without documents              |
| `platform-health-review`            | Platform health review                     | Review the platform summary                         | Thirty minutes without a review              |
| `request-information`               | Request information and wait for the reply | Add a note when the reply arrives                   | Three days without a reply                   |
| `review_routing`                    | Triage with a decision table               | A decision table, not a process, so nothing waits   | None                                         |
| `rule-tuning-approval`              | Rule tuning approval                       | Complete the tasks                                  | None                                         |
| `sanctions-hit-adjudication`        | Sanctions hit adjudication                 | Adjudicate and confirm                              | None                                         |
| `source-of-funds-request`           | Source of funds request                    | Add a note when the evidence arrives                | Five days without evidence                   |
| `suspicious-activity-report-filing` | Suspicious activity report filing          | Draft, approve, file                                | A two day filing deadline that escalates     |
| `triage-new-case`                   | Triage with a decision table               | Review in the queue the table names                 | None                                         |

The branches that need real time are the processes' own protection against silence, so a demonstration finishes by the
first way instead and the timer branch is shown by the diagram.

## People a path needs

Four eyes needs two people who hold the approving role, so a stack with one user cannot finish a close: the
demonstration has `Administrator` and `Reviewer` for that reason, and a case page that has nobody left to approve says
so instead of waiting. Two reviews need three: a requester and two reviewers, which is why the pages name `Supervisor`,
`Administrator` and `Reviewer`. A demonstration scenario case is used once; to repeat a scenario start the process by
hand on the case again once the first instance has finished.
