---
layout: default
title: Processes
nav_order: 10.5
has_children: true
---

# Processes

A **process** is a business process drawn as a BPMN diagram and run by a stock process engine, Fluxnova (a maintained fork of
Camunda 7), beside Jube. A process can start when something happens to a case, wait for a person to complete a task,
call back into Jube to change a case or send a message, and finish, with every step recorded and every diagram
visible as a picture.

The feature is **on in the Docker quickstart** (the compose file starts the engine and sets `EnableProcess` to `True`, and the ready-made processes are installed with their bindings switched off, except the close binding of the demonstration Case Workflow and the approval binding of the demonstration model) and **off by default everywhere else**, because a bare deployment has no engine to talk to. It is **additive** either way. With `EnableProcess` left at `False`, no table is read, no hook
is evaluated and no screen is shown that was not there before: cases, forms, actions, macros and approvals behave
exactly as they always have. Nothing in the case management system depends on a process being available. Where the
engine is off, each process page (definitions, hooks, status, map, instances, tasks) and the Processes card of a model
and of a case workflow say that the engine is off instead of loading, no process request is sent, and the waiting-tasks
panels on Cases and Models stay hidden.

{% comment %}SHOT id=process-engine-off-note
     route=/administration/processes
     steps=none
     frame=page
     state=the Process definitions page of an installation started with EnableProcess left at False, showing the note The process engine is off with its explanation, and no list of definitions
     conveys=where the process engine is off a process page says so and how to turn it on, rather than loading and failing
     alt=The Process definitions page with the heading The process engine is off and a paragraph saying that this installation was started without the process engine and how to turn it on{% endcomment %}

![The Process definitions page with the heading The process engine is off and a paragraph saying that this installation was started without the process engine and how to turn it on](process-engine-off-note.png)

This section has three guides, a set of worked scenarios, walk throughs and a record of the decisions behind the design.

| Guide                                      | For                                   | Read it to                                                            |
|--------------------------------------------|---------------------------------------|-----------------------------------------------------------------------|
| [Analyst's guide](AnalystsGuide/index.md)  | People who work cases                 | Find and complete the tasks a process has asked of you                |
| [Designer's guide](DesignersGuide/index.md) | People who draw and approve processes | Author a diagram, understand what the guard refuses and why, wire hooks |
| [Operator's guide](OperatorsGuide/index.md) | People who run Jube                   | Switch the feature on, watch it, and know what happens when the engine is down |
| [Scenarios](Scenarios/index.md)            | Anyone learning by doing              | Follow a seeded worked example from the demonstration data, as the people who would do it |
| [Walk throughs](Walkthroughs/index.md)    | Anyone who wants to see a process end to end | Follow a process from the first button to its end, and see the result of walking every seeded process |
| [Decisions](Decisions/index.md)            | Anyone asking "why is it like this?"  | See each design decision, the reason and the alternative rejected     |

## Vocabulary

These terms are used consistently across every page. The wording is deliberate: everything on these pages is a
**process**, and the word **workflow** is kept for what it has always meant in Jube, the **Case Workflow** that owns a
case's statuses, forms, actions and macros. The two are different things that work together: a form of a Case Workflow
can start a process.

| Term                | Meaning                                                                                                                                                      |
|---------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Process definition  | A BPMN (and optional DMN decision table) document with a key, such as `review-alert`. It has numbered versions.                                              |
| Version             | One saved state of a definition. A version is *submitted* by its maker and *approved* by someone else before it can run.                                       |
| The guard           | A check every definition passes on submission and again on approval. It refuses anything that could run code or reach beyond Jube's own vocabulary.           |
| Instance            | One running (or finished) copy of a definition, usually for one case.                                                                                        |
| Business key        | The identifier an instance is about. For case events it is the case id.                                                                                      |
| Event               | Something that happened in Jube that a process may care about, such as a case being created or closed. Events are declared; nothing else is offered.          |
| Hook                | A rule saying "when this event happens, start this process (or message the waiting one)". Hooks are the only way events reach a process.                     |
| Outbox              | The durable queue between an event and the process engine. An event is written to it in the same database as the change that caused it.                       |
| Emission            | The permanent record, with the event as searchable JSON, of every attempt to hand an event to the process machinery, including the ones that failed or were skipped. |
| Step                | A service task in the diagram. The engine posts the work to a named **topic**; Jube performs it and reports the outcome.                                     |
| Topic               | The name that connects a service task to something Jube can do, such as `jube.case.set-status`. Topics belong to four families (see the Designer's guide).     |
| Task                | A user task: a place where the process waits for a person, usually to complete a case form.                                                                    |
| Incident            | A step that failed after its retries. It is visible, and retryable by someone who holds the right permission.                                                  |
| Run-as account      | The user a definition's automatic steps act as. It is chosen and approved with the definition.                                                                |
| Initiator           | The person whose action started an instance. Agent steps act with the initiator's own access.                                                                |

## What is built, and what is not yet

{% comment %}SHOT id=process-map-page
     route=/administration/processes/map
     steps=none
     frame=page
     state=the Process map page for the demonstration setup, with the connected diagram of the model, its case workflow and the processes attached, and below it a collapsible card for each case workflow listing every status, form, macro, action and hook with the process attached or the words nothing attached
     conveys=the whole arrangement of models, case workflows and processes is generated from the live setup on one page, and an only-items-with-a-process filter narrows it
     alt=The Process map page with a diagram of models, case workflows and attached processes above a collapsible card per case workflow that lists every status, form, macro, action and hook and the process attached to each{% endcomment %}

![The Process map page with a diagram of models, case workflows and attached processes above a collapsible card per case workflow that lists every status, form, macro, action and hook and the process attached to each](process-map-page.png)

Built and verified against a real engine:

- The guard, the approval of definitions (maker and checker), versions with their diagrams, and deployment of an approved version to the engine.
- Hooks, the outbox, the idempotent starter, and the emission record. A process can be attached to a form, macro, status or action from the entity itself, so using it runs the process.
- The step worker with its ledger (a step that is redelivered repeats no side effect), the case operations and notification topics, and the run-as identity.
- Tasks: a person sees the tasks their role may complete, claims one (which also locks its case to them) or completes it directly, opens the case form from the task, and completes it through the same case form service the rest of the product uses.
- Seventeen events: fifteen about cases (creation, status changes, closing, reopening, notes, form submissions, assignment, escalation, checklist SLA breaches, research, diary changes, payment hold decisions, macro runs, and override requests and decisions), a process task becoming overdue, and an activation rule matching.
- A reconciler that re-runs the guard over approved definitions, suspends any that no longer pass, and redeploys approved definitions an engine has lost.
- Eight case actions can be decided by a process: close, status move, reopen, hold release, hold refusal, form submission, macro run and adding a note. A binding on the Case Workflow, status, form, macro or action makes the action a decision request that the process applies (after checking the case has not changed and that someone other than the requester approved) or rejects; the case shows it is waiting for review, the requester can withdraw it, and if the process cannot run the action is refused. The case page lists every request with who asked, who reviewed and the process diagram with progress. Verified against a real engine for close, and by service tests for every kind.
- Reviewers approve or reject from Needs your action on the Cases page; the outcome and reason reach the process as variables, so a diagram can route on them. A ready-made `decision-review` process is installed approved into every tenant, with a disabled close binding in the demonstration workflow.
- Completion policies: a process that a hook or binding started can hold its case, so it cannot be closed (or cannot leave a status) until the process ends. An administrator can release a stuck case by cancelling the instance with a reason.
- Decision requests can expire (in the binding or by a `jube.decision.expire` step), and the requester is told in the bell when a request is rejected, expired, failed or withdrawn by someone else.
- Instance pages with the diagram, history markers and incidents, and a status page with the engine's health, backlog and counters.
- Tools for Ask Jooby to read all of this.
- Task policies: a due time (`jube.due`, or `jube.dueBusiness` to count working hours through the tenant's working calendar) with an overdue badge, a bell notice and an event, a different-person rule (`jube.differentPerson`), idle-claim release and reassignment of a task to another person with a reason.
- Approvals of a model's changes (maker-checker) can be taken by a process: the approval step records each reviewer's approval through the ordinary approval service, and the ordinary buttons can be left usable or refused.
- A ready-made library of twenty four processes, installed approved and switched off: eight general ones (review and decide, two reviews then decide, approve a change, escalate on breach, request information, triage a new case, the platform health review and the `review_routing` decision table) and sixteen that each teach one of the [Scenarios](Scenarios/index.md).
- The **Process map** page and a **Case workflows and processes of this model** panel on the model record show every status, form, macro, action and hook of each case workflow with the process attached to it, and the case page and cases list show where each case stands.
- The Docker quickstart starts the engine and switches the feature on.

Not yet available, and said so plainly so nobody plans around them:

- **Agent steps.** The topics are reserved and validated, but running an Ask Jooby turn from a step needs the turn governor, which is still to be merged.
- **The step library** beyond the case and notification topics: SQL, web call, .NET and R steps.
- **Approval of hooks** by a second person (definitions already have it).

These gaps are tracked in the plan's audit and in the [Decisions](Decisions/index.md) page.
