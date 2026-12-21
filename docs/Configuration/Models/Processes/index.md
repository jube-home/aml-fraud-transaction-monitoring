---
layout: default
title: Processes
nav_order: 18.5
has_children: true
parent: Models
grand_parent: Configuration
---

# Processes

A **process** is a business process drawn as a BPMN diagram and run by a stock process engine, Fluxnova (a maintained
fork of
Camunda 7), beside Jube. A process can start when something happens to a case, wait for a person to complete a task,
call back into Jube to change a case or send a message, and finish, with every step recorded and every diagram
visible as a picture.

The feature is **on in the Docker quickstart** (the compose file starts the engine and sets `EnableProcess` to `True`,
and the ready-made processes are installed with their bindings switched off, except the close binding of the
demonstration Case Workflow and the approval binding of the demonstration model) and **off by default everywhere else**,
because a bare deployment has no engine to talk to. It is **additive** either way. With `EnableProcess` left at `False`,
no table is read, no hook
is evaluated and no screen is shown that was not there before: cases, forms, actions, macros and approvals behave
exactly as they always have. Nothing in the case management system depends on a process being available. Where the
engine is off, each process page (definitions, status, map, instances, tasks) says that the engine is off instead of
loading, records show no process cards, no process request is sent, and the waiting-tasks
panels on Cases and Models stay hidden.

{% comment %}SHOT id=process-engine-off-note
     route=/administration/processes
     steps=none
     frame=page
     state=the Process definitions page of an installation started with EnableProcess left at False, showing the note The process engine is off with its explanation, and no list of definitions
     conveys=where the process engine is off a process page says so and how to turn it on, rather than loading and failing
     alt=The Process definitions page with the heading The process engine is off and a paragraph saying that this installation was started without the process engine and how to turn it on{% endcomment %}

![The Process definitions page with the heading The process engine is off and a paragraph saying that this installation was started without the process engine and how to turn it on](process-engine-off-note.png)

This section has three guides, a set of worked scenarios and walk throughs.

| Guide                                       | For                                          | Read it to                                                                                                   |
|---------------------------------------------|----------------------------------------------|--------------------------------------------------------------------------------------------------------------|
| [Analyst's guide](AnalystsGuide/index.md)   | People who work cases                        | Find and complete the tasks a process has asked of you                                                       |
| [Designer's guide](DesignersGuide/index.md) | People who draw and approve processes        | Author a diagram, understand what the guard refuses and why, wire case events                                |
| [Operator's guide](OperatorsGuide/index.md) | People who run Jube                          | Switch the feature on, watch it, and know what happens when the engine is down                               |
| [Scenarios](Scenarios/index.md)             | Anyone learning by doing                     | Follow a worked example on the demonstration data, as the people who would do it                             |
| [Walk throughs](Walkthroughs/index.md)      | Anyone who wants to see a process end to end | Follow a process from the first button to its end, and see the result of walking every demonstration process |

## Vocabulary

These terms are used consistently across every page. The wording is deliberate: everything on these pages is a
**process**, and the word **workflow** is kept for what it has always meant in Jube, the **Case Workflow** that owns a
case's statuses, forms, actions and macros. The two are different things that work together: a form of a Case Workflow
can start a process.

| Term               | Meaning                                                                                                                                                              |
|--------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Process definition | A BPMN (and optional DMN decision table) document with a key, such as `review-alert`. It has numbered versions.                                                      |
| Version            | One saved state of a definition. A version is *submitted* by its maker and *approved* by someone else before it can run.                                             |
| The guard          | A check every definition passes on submission and again on approval. It refuses anything that could run code or reach beyond Jube's own vocabulary.                  |
| Instance           | One running (or finished) copy of a definition, usually for one case.                                                                                                |
| Business key       | The identifier an instance is about. For case events it is the case id.                                                                                              |
| Event              | Something that happened in Jube that a process may care about, such as a case being created or closed. Events are declared; nothing else is offered.                 |
| Case event         | A rule of a Case Workflow saying "when this happens to a case, start this process (or message the waiting one)".                                                     |
| Outbox             | The durable queue between an event and the process engine. An event is written to it in the same database as the change that caused it.                              |
| Emission           | The permanent record, with the event as searchable JSON, of every attempt to hand an event to the process machinery, including the ones that failed or were skipped. |
| Step               | A service task in the diagram. The engine posts the work to a named **topic**; Jube performs it and reports the outcome.                                             |
| Topic              | The name that connects a service task to something Jube can do, such as `jube.case.set-status`. Topics belong to four families (see the Designer's guide).           |
| Task               | A user task: a place where the process waits for a person, usually to complete a case form.                                                                          |
| Incident           | A step that failed after its retries. It is visible, and retryable by someone who holds the right permission.                                                        |
| Run-as account     | The user a definition's automatic steps act as. It is chosen and approved with the definition.                                                                       |
| Initiator          | The person whose action started an instance. Agent steps act with the initiator's own access.                                                                        |

## What a process can do

{% comment %}SHOT id=process-map-page
     route=/administration/processes/map
     steps=none
     frame=page
     state=the Process map page for the demonstration setup, with the connected diagram of the model, its case workflow and the processes attached, and below it a collapsible card for each case workflow listing every status, form, macro, action and case event with the process attached or the words nothing attached
     conveys=the whole arrangement of models, case workflows and processes is generated from the live setup on one page, and an only-items-with-a-process filter narrows it
     alt=The Process map page with a diagram of models, case workflows and attached processes above a collapsible card per case workflow that lists every status, form, macro, action and case event and the process attached to each{% endcomment %}

![The Process map page with a diagram of models, case workflows and attached processes above a collapsible card per case workflow that lists every status, form, macro, action and case event and the process attached to each](process-map-page.png)

- Definitions are approved by a second person (maker and checker), keep their versions with their diagrams, are checked
  by the guard on submission and again on approval, and only an approved version is deployed to the engine. A reconciler
  re-runs the guard over approved definitions, suspends any that no longer pass, and redeploys any the engine has lost.
- A process is started by a case event, by a form, macro, status or action that it is attached to, by an Activation
  Rule, or by hand. Events are delivered through an outbox, so a case change never waits for the engine and never fails
  because of it, and every attempt is recorded.
- Steps change cases, send messages, call Jube tools, ask an Ask Jooby agent or ask the language model. They act as the
  definition's run-as account with that account's permissions and no more (agent steps with the initiator's), and a
  redelivered step repeats no side effect.
- People complete tasks, which may carry a due time (counted in working hours if wanted), a rule that a different person
  must do them, idle release and reassignment. Claiming a task locks its case to the person.
- Eight case actions can be decided by a process: close, status move, reopen, hold release, hold refusal, form
  submission, macro run and adding a note. The action is held as a decision request until the process applies or rejects
  it, after checking that the case has not changed and that someone other than the requester approved. If the process
  cannot run, the action is refused and never made without its review.
- Approval of a model's changes (maker-checker) can be taken by a process.
- A process can hold its case until it ends, and decision requests can expire. The requester is told in the bell when a
  request is rejected, expired, failed or withdrawn by someone else.
- A library of ready-made processes is installed approved into every tenant, with almost every binding switched off, and
  each of the [Scenarios](Scenarios/index.md) teaches one of them.
- The **Process map** page, the model record, the case page and the cases list show what is attached to what and where
  each case stands, and Ask Jooby can read all of it.

## Limits

- `jube.step.` topics (SQL, web call, .NET and R steps) are reserved and checked by the guard but cannot be executed.
  Use a tool step, a notification step or an agent step.
- Case events have no second-person approval. Definitions do.
- An action that the platform takes on its own, without a person asking, is not held for a decision.
- A note held for review has no identifier yet, so attachments cannot be sent with it.
