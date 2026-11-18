---
layout: default
title: Designer's Guide
nav_order: 2
parent: Processes
---

# Designer's Guide

This guide is for the people who draw processes, approve them and decide what starts them. It needs the *Author
Process Definitions* permission (81) to draw and submit, and the approval permission, held by a different person, to
approve.

## The life of a definition

1. **Draw** a BPMN diagram (and, if you need a decision table, a DMN document) in any BPMN editor. The diagram's process
   id is its **key**, for example `review-alert`.
2. **Submit** it on the Process definitions page. The guard runs immediately. If it refuses, you are told which
   element or attribute and why, and nothing is saved as approvable.
3. A **different person** reviews the diagram, which the page renders as a picture, and approves. The guard runs again
   on approval, and the stored text must match the hash that was checked. An approver cannot approve what they
   submitted.
4. On approval the version is deployed to the engine under the tenant's own engine tenant (`jube-<tenant id>`), so
   one tenant's definitions are invisible to another's.

Each save is a new numbered version, and the version history keeps every diagram. Only an approved version can be
started; editing never changes what is already running.

## What the guard accepts, and what it refuses

The engine can run scripts, Java classes and expressions. Jube never lets a definition do any of that. The guard
works from an **allow-list**: anything not named below is refused. Each refusal carries a short code such as
`ElementNotAllowed`, `ExpressionNotAllowed`, `FormKeyNotAllowed` or `ErrorBoundaryRequired`, and the line in the document.

**Allowed BPMN elements:** start, end, intermediate catch and throw events, boundary events, service tasks, user
tasks, business rule tasks, call activities, exclusive, parallel, inclusive and event-based gateways, sub-processes,
sequence flows, lanes, annotations, message, timer, error and terminate event definitions, and condition expressions
in the restricted grammar below. **Allowed DMN elements:** decisions, decision tables, inputs, outputs, rules,
literal expressions in the restricted grammar, and their requirements.

**Refused outright, with the reason shown to the author:**

| What                                                                                       | Why it is refused                                                              |
|--------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------|
| Script tasks and script or expression attributes (`class`, `delegateExpression`, `expression`, `scriptFormat`, `resource`, `implementation`, `language`) | They run arbitrary code inside the engine                                       |
| Any element or attribute not on the allow-list                                             | The default is no                                                              |
| A document above 2,000,000 bytes, 5,000 elements, nesting of 64, 4,096 characters in an attribute or 16,384 in a text node | A defence against resource exhaustion                                           |
| A service task whose topic is not in a known family                                        | Only what Jube can perform may be requested                                    |
| A user task whose form key is not a case form key, or whose candidate groups are not plain role names | The task panel only renders case forms, and groups must not be computed         |
| Names, keys and identifiers outside the allowed shapes                                     | They are used in screens and in the engine's own storage                        |
| DOCTYPE declarations and processing instructions in the XML                                | They are the route to reading files and calling out during parsing              |
| A definition with no `historyTimeToLive`, more than one process, or a key outside the allowed shape | History must have a retention, and one document defines one process             |
| Engine objects and Java names in an expression (`execution`, `task`, `runtimeService`, `java`, `System` and similar) | They would reach the engine's own services                                     |

**Conditions** on gateways and flows, and DMN literal expressions, must be a single `${...}` using comparisons
(`==`, `!=`, `<`, `>`, `<=`, `>=`, or `eq`, `ne`, `lt`, `gt`, `le`, `ge`), `and`, `or`, `not`, `empty`, string, number,
`true`, `false` and `null` literals, brackets and variable names. There is no function call, member access or
assignment, so a condition can only read what the process already holds. An expression anywhere else, such as in an
attribute, is refused.

Every service task of the `agent`, `step` and `case` families must have an error boundary event. A step that can fail
without a modelled path would otherwise stop the instance with an incident nobody planned for.

## Starting a process: hooks

A **hook** is the only thing that connects a case event to a process. It needs the *Administer Process Hooks*
permission (85).

| Field                    | Meaning                                                                                                                              |
|--------------------------|--------------------------------------------------------------------------------------------------------------------------------------|
| Event                    | One of the fifteen declared events (below)                                                                                             |
| Scope                    | Optional. Narrows the hook to one scope of the event, such as one Case Workflow. Empty matches all.                                      |
| Mode                     | **Start** creates a new instance. **Correlate** sends a message into the instance already waiting for the same business key.         |
| Definition key           | The process to start. Its latest version must be approved. For Correlate it names the process the message is for.                    |
| Message name             | The message to send (Correlate only)                                                                                                 |
| Variable mapping         | Maps process variable names to event variable names. Only variables the event declares can be mapped.                                |
| Allow re-entry           | Off by default. An event caused by a process step does not start another instance, which prevents loops. Turn on only for a deliberate cycle. |
| Enabled                  | A paused hook does not queue events for later; events arriving meanwhile are not delivered to it.                                    |
| One instance per key     | On: one instance per business key however often the event arrives (the usual choice)                                                 |
| Start rate               | Most instances the hook may start in a minute                                                                                        |
| Concurrency              | Most instances of the process that may run at once                                                                                   |

### Events and the variables they expose

A hook can map only these. Nothing else about a case is offered, so a diagram never sees more than it is meant to.

| Event                   | Variables                                                                                                   |
|-------------------------|-------------------------------------------------------------------------------------------------------------|
| 1 Case created          | caseId, caseWorkflowId, caseKey, caseKeyValue, priority, status                                             |
| 2 Case status changed   | caseId, caseWorkflowId, caseKeyValue, priority, status, statusGuid, previousStatus, changedByEngine         |
| 3 Case closed           | caseId, caseWorkflowId, caseKeyValue, closeReason, closedByEngine                                           |
| 4 Case note added       | caseId, caseWorkflowId, caseKeyValue, noteId, actionId, actionGuid                                          |
| 5 Case form submitted   | caseId, caseWorkflowId, caseKeyValue, formId, formGuid, formEntryId                                         |
| 6 Case assigned         | caseId, caseWorkflowId, caseKeyValue, assignedTo, previousAssignee, locked                                  |
| 7 Case escalated        | caseId, caseWorkflowId, caseKeyValue, previousStatus, status, priority                                      |
| 8 Case checklist SLA breached | caseId, caseWorkflowId, caseKeyValue, itemId, itemName, checklistName, dueDate                        |
| 9 Case research recorded | caseId, caseWorkflowId, caseKeyValue, researchId, source (User or AskJooby)                                 |
| 10 Case diary changed   | caseId, caseWorkflowId, caseKeyValue, diaryDate, cleared (true when the diary was taken off)                 |
| 11 Case payment hold decided | caseId, caseWorkflowId, caseKeyValue, decision (released or refused), holdState                         |
| 12 Case macro run       | caseId, caseWorkflowId, caseKeyValue, macroId, macroGuid, macroName                                          |
| 13 Case override requested | caseId, caseWorkflowId, caseKeyValue, overrideId, overrideKey                                             |
| 14 Case reopened        | caseId, caseWorkflowId, caseKeyValue, priority, status, previousStatus                                       |
| 15 Case override decided | caseId, caseWorkflowId, caseKeyValue, overrideId, decision (approved or rejected)                           |

(`caseWorkflowId` is the id of the case's Case Workflow.)

## Attaching a process to a form, macro, status, action or model

{% comment %}SHOT id=process-binding-panel
     route=/models
     steps=open-default-model, open-hub:Cases Workflows, open-first-row, scroll-to:Decide with a process
     frame=page
     state=the Cases Workflow record opened with the Decide with a process panels for closing, reopening, releasing a hold and refusing a hold, each with a process key, an Enabled switch, the completion policy or required reviewers and the expiry
     conveys=a process is attached to an action on the entity itself, and each decision has its own panel
     alt=A Cases Workflow record with Decide with a process panels showing process key, enabled switch, reviewers and expiry for each decision{% endcomment %}

![A Cases Workflow record with Decide with a process panels showing process key, enabled switch, reviewers and expiry for each decision](process-binding-panel.png)


The process is set up **on the entity itself**, like a web hook, and is **elective**: nothing happens until a process is
named and the binding is enabled. Open a Case Workflow form, macro, status or action in the Models page and find the **Start a
process** panel below its settings (it needs permission 85, *Administer Process Hooks*). Below it are the *Decide with a process* panels, described under *Letting a process decide an action*:

| Entity | The process starts when | Event used |
|--------|-------------------------|------------|
| Form   | the form is submitted   | 5 case form submitted |
| Macro  | the macro is run        | 12 case macro run |
| Status | a case moves into the status | 2 case status changed |
| Action | a note is filed under the action | 4 case note added |

- **Process key.** The BPMN process to start; its latest version must be approved.
- **Variables.** With no mapping the process receives every variable the event declares under the same name, so a step can
  read `caseId`, and for a form `formEntryId`. Only declared variables can be handed over.
- **Enabled** switches the binding off without removing it. **Also react when a process step caused this** is off by
  default, so a form submitted from a process task does not start a second instance from inside the first.
- **One process per use.** A bound form starts a new instance for every submission, because each submission is separate
  work. The binding is by the entity's stable guid, so a new version of the form keeps its process.
- **One binding per entity.** Saving again updates it; removing it stops the process starting.
- **Without a binding, nothing changes.** A form, macro or status with no process behaves exactly as it always has, and
  with the process feature off the panel does not appear.

Underneath, a binding maintains one hook that does the starting. That hook appears on the hooks page marked *Managed by a
binding*, and can be changed only by changing the binding. Ordinary hooks, which start a process from any of the fifteen
events regardless of which form, macro or status was involved, still exist for cases a binding does not fit.

A **model** takes one binding, for approving a change to the model (see *Approving a model's changes with a process*
below). A decision binding carries **Reviewers needed** (1 to 10, the number of different people other than the requester
who must complete a task before the action is applied); the approval binding of a model also carries **Leave the ordinary
Approve and Reject buttons usable beside the process**.

## Doing things: topics

A service task names a **topic** and Jube performs it. A step's results come back as variables named
`<activity id>_<name>`, so two steps never overwrite each other.

| Family       | Topics                                                                                                                                             |
|--------------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| `jube.case.` | `set-status`, `assign`, `close`, `add-note`, `run-macro`, `check-checklist-item`, `release-hold`, `refuse-hold`                                    |
| `jube.notify.` | `email`, `sms`, `http`                                                                                                                           |
| `jube.decision.` | `apply`, `reject`. Used by a process that decides closing a case, see below.                                                                   |
| `jube.agent.`  | Reserved for Ask Jooby steps. Validated by the guard; not yet executable.                                                                          |
| `jube.step.`   | Reserved for the step library (SQL, web call, .NET, R). Validated by the guard; not yet executable.                                                |

A case topic acts **as the definition's run-as account**, checked against that user's permissions exactly as if they
had done it on the case page, so the process can never do more than the account may. The run-as account is chosen
and approved with the definition. The initiator's identity is held in variables the starter writes; an author cannot
set them.

If a step is refused, the outcome is a **modelled error** you can route on. The error codes are `not_permitted`,
`step_refused`, `guard_blocked`, `budget_exhausted`, `wrap_up` and `outcome_unknown`. If the outcome of a call cannot
be known (for example the connection broke after sending), the step does not repeat the side effect: it fails for a
person to look at, with `outcome_unknown`.

A step that is delivered twice performs its side effect once. The step ledger records each step's outcome and a
redelivery replays the recorded outcome.

### Holding a case while a process runs: completion policies

A process that starts when a form, macro, status or action is used (or from any hook) can **hold the case** until it has
finished. The setting is *While the process runs* in the same panel (or on the hook), and it is elective:

| Policy | Effect while an instance this binding or hook started for the case is still running |
|--------|--------------------------------------------------------------------------------------|
| 0 Nothing | The case is unaffected (the default). |
| 1 The case cannot be closed | Closing the case, however it is done, is refused until the process ends. |
| 2 The case cannot leave this status | Status bindings only. Moving the case out of that status is refused until the process ends. A policy of 2 never blocks a close. |

The check sits in the case update, so the page, API, Ask Jooby, bulk close and process steps are all held alike; it also
applies to the apply step of a decision. The person is told which process is holding the case. When a close is attempted
the engine is asked whether each holding instance has finished, so the hold lifts the moment the process ends without
waiting for anything; if the engine cannot be asked the hold stays, because the alternative is to let a case close that a
process was meant to finish first.

A process that is genuinely stuck can be released by an administrator of process incidents (permission 84), who
**cancels the instance** from its page with a reason. The cancellation is recorded on the instance (who, when, why), the
engine instance is cancelled, and the case is free. Only a hook or binding that starts a process can hold a case; a process
that decides an action cannot, because the decision request already blocks the same kind of action on the case.

## Letting a process decide an action

Eight actions on a case can be handed to a process, which then decides whether and when they happen. Each is
**elective** and set up on the thing it concerns, in the same panel area as the processes that start (permission 85,
*Administer Process Hooks*). With nothing named, or the binding disabled, the action works exactly as it always has.

| Decision | Bound on | Set in the panel | The action that is held |
|----------|----------|------------------|-------------------------|
| 1 Close | the Case Workflow | Decide with a process: a case of this workflow is closed | Closing a case of the workflow |
| 2 Status move | the status moved *into* | Decide with a process: a case is moved into this status | Any change that puts a case into that status, including an escalation |
| 3 Reopen | the Case Workflow | a closed case of this workflow is reopened | Reopening a closed case |
| 4 Hold release | the Case Workflow | a held payment of this workflow is released | Releasing a held payment |
| 5 Hold refusal | the Case Workflow | a held payment of this workflow is refused | Refusing a held payment |
| 6 Form | the form | this form is submitted | Submitting the form |
| 7 Macro | the macro | this macro is run | Running the macro |
| 8 Note | the Case Workflow Action | a note is filed under this action | Adding a note under the action |

Each entity can have a decision and also a process that starts when it is used (a form can both start a process and be
decided). A Case Workflow can have decisions 1, 3, 4 and 5 at the same time, each with its own process.

What happens once a decision is bound:

1. The person does the action as usual. Jube checks it exactly as it always did, so they get the usual errors at once
   (checklist, locks, permissions, validation, a payment that is not held).
2. Jube stores a **decision request** holding exactly what would have been applied, starts your process with it and tells
   the person the action is waiting for review. Nothing has changed yet, and the person keeps the case lock.
3. Your process runs. It ends in `jube.decision.apply` or `jube.decision.reject`.
4. If the process cannot be started, or there is no engine, the action is refused and nothing changes. It is never made
   without its review.

The gate is in the service that performs the action, so every way of doing it passes through: the case page, the API,
Ask Jooby, a process's own `jube.case.*` step and bulk close. A caller that knows nothing about decisions receives a
*pending* result (HTTP 202) and never believes the action happened. One exception is deliberate: **a form completed as a
task of a running process is never held**, because it is that process's own step.

### What your process receives

Always: `requestId`, `decision` (`close`, `status-move`, `reopen`, `hold-release`, `hold-refuse`, `form`, `macro` or `note`),
`caseId`, `caseKeyValue`, `caseWorkflowGuid` and `requester`. In addition:

| Decision | Extra variables |
|----------|-----------------|
| close | `closedReasonId`, `closedReasonNote` |
| status move | `statusGuid` (the status moved into), `previousStatusGuid` |
| hold release, hold refusal | `holdEntryGuid` (the held transaction), `reason` |
| form | `formGuid`, `formId` |
| macro | `macroGuid`, `macroId` |
| note | `actionGuid`, `actionId` (the note text is not passed: it stays in the request) |

Long text is cut to 1,000 characters in a variable; the full request is kept on the decision request.

### Ending the process

- **`jube.decision.apply`** performs the action exactly as the person asked, as the requester, so the case history shows
  what a direct action would have shown. It does not trust the diagram. It checks that the request is still pending and
  was made by this process instance, that the case's status and closed state are unchanged since the request, and that
  **at least one person other than the requester, holding the case permission, completed a task of this instance**. A
  diagram can ask for more by setting `requiredApprovers` (1 to 10) and can never ask for fewer. The action is then
  validated by its own service again (a payment already decided, a case now locked by someone else, a form that no longer
  validates) and a refusal fails the request with the service's reason.
- **`jube.decision.reject`** refuses it. Set `reason` and it is recorded on the request; the case is untouched and the
  action can be asked for again.

Both are error-handled topics, so the guard requires an error boundary on each. The modelled errors are
`decision_not_approved` (too few approvers; the request stays pending so the diagram can send it back to review),
`decision_stale` (the case changed; the request is marked failed and the person asks again), `decision_not_pending`
(withdrawn or already settled) and `step_refused` (the action itself was refused). A step acts only on a request made by
its own process instance.

### How a reviewer approves or rejects

A task that belongs to a decision request shows **Approve** and **Reject** buttons and a reason box in My tasks. Choosing
one completes the task and hands the process two variables named after the task: `<task id>_outcome` (`approve` or
`reject`) and `<task id>_reason` (what the reviewer typed, if anything). A gateway after the task can route on the
outcome, and the reject and expire steps use the reviewer's reason as the request's reason when they have none of their
own (`reason` set explicitly still wins). Any task can carry an outcome in the same way (a short lower-case word of up to
32 letters, digits or hyphens), so the same idea works for routes you invent, for example `escalate`.

The condition on the flow that leaves the gateway for the reject step is
`${!empty review_outcome && review_outcome == 'reject'}` (for a task whose id is `review`); the other flow is the gateway's
default, so a task completed with no outcome is treated as an approval and the apply step still checks that someone other
than the requester completed it.

### Expiry

A request that nobody decides can expire in two ways, and either or both can be used:

- **In the binding.** *Expire a request after (hours)*, from 1 to 8,760, stamps each new request with the time it will
  expire. A sweeper checks every minute; a request still waiting past its time is marked **Expired**, its process instance
  is cancelled in the engine, and the requester is told. Empty means it never expires by itself.
- **In the diagram.** A timer boundary can lead to a **`jube.decision.expire`** service task, which marks the request
  Expired (set `reason` to say why; the default is "No decision was made in time."). Use it when the deadline depends on
  the case, for example a different time per risk band. Like the other decision steps it needs an error boundary.

An expired request never changes again, so a late approval finds nothing to apply (`decision_not_pending`) and the person
can ask again. Expiry is not rejection: the requester's notice says *Expired*, and reports can tell the two apart.

### Telling the requester

When a request ends without the action being made, the requester receives a bell notice that names the action, the case,
the outcome and the reason, and opens the case. This covers **Rejected**, **Expired**, **Failed** (the case changed, or the
action itself was refused when it was applied) and **Withdrawn** by someone other than the requester. An applied request
needs no notice because the action visibly happened, and a requester who withdraws their own request already knows.

Three decision steps exist: `apply`, `reject` and `expire`. A binding can be saved only for an approved process that contains a `jube.decision.apply` step, so an action can never
be sent to a process that could not apply it.

**Two requests of the same kind on one case cannot be pending together**: a second attempt reports the first. Requests
of different kinds are independent. A form that is bound as a decision and also starts a process starts the process
for the submission only when the person submits directly; a submission applied by the decision step is marked as made
by the process, so the start is not repeated.

## The ready-made processes

Jube installs a small library into every tenant, approved, so a decision can be bound without drawing anything. It is
installed by the catalogue reconciler (at start-up and every ten minutes), only when `EnableProcess` and
`ProcessLibraryInstall` are on, and only once per tenant and key: a process you have since replaced or edited is never
overwritten, and a library process that no longer passes the deployment guard is logged and skipped. Approval is recorded
as `Administrator`, the house style for seeded rows. The library changes no behaviour by itself.

| Key | Name | What it does |
|-----|------|--------------|
| `decision-review` | Review and decide | One review task for the role named `Administrator`. Approve applies the decision, reject refuses it with the reviewer's reason, seven days without a review expires it. If the apply step finds nobody other than the requester approved, the request is rejected rather than left waiting. It works for every kind of decision. |
| `decision-two-reviews` | Two reviews then decide | Two different reviewers one after the other, either can reject, both must approve. Bind it with `RequiredApprovers` of 2. Seven days without a review at either step expires it. |
| `approval-review` | Approve a change | One reviewer other than the maker approves or rejects a change to a model. See *Approving a model's changes with a process*. |
| `escalate-on-breach` | Escalate on breach | A task for the `Administrator` role, due in four hours, started by a hook on the *case checklist SLA breached* event. |
| `request-information` | Request information | A task to ask for information, then wait for a message named `information-received`, which starts a review of the reply; three days of silence start a task to chase it. |
| `triage-new-case` | Triage a new case | Looks up the review queue in the `review_routing` decision table and creates a review task, with a shorter due time for senior cases. Started by a hook on the *case created* event. |
| `review_routing` | Review routing | A DMN decision table naming the review queue from a case's priority (4 and above is senior). Edit it to match the tenant, then submit and approve it. |

To use it, open the Case Workflow (or status, form or macro), find the *Decide with a process* panel for the action, type
`decision-review` as the process key and switch it on. In the demonstration workflow, *Detailed Account Financial
Transactions Cases*, a close binding to `decision-review` is already present and **switched on**, and the demonstration model has an approval binding to `approval-review` that is also switched on; the reopen, hold release and hold refusal bindings are present and **switched off**. Close case PRC-CLOSE-1 to see the feature end to end.

The review task is offered to the role named `Administrator`, because a library process cannot know a tenant's role
names. To use a different role, **clone** the process: open it in the process catalogue, change the candidate group on the
review task, submit it, and have a second person approve it. The clone is a new version, so the library version is left as
it was.

Alongside the library, the demonstration workflow gets **switched-off** bindings: close, reopen, hold release and hold
refusal to `decision-review`, two **switched-off** hooks, *Escalate on checklist breach* and *Triage new cases*, and one **switched-on** hook, *Information received*, which turns a note added to a case into the message `information-received` for a waiting *Request information* process. The
demonstration model gets a switched-off approval binding to `approval-review`. Nothing changes until you switch one on.

## Approving a model's changes with a process

{% comment %}SHOT id=process-model-workflows
     route=/models
     steps=open-default-model
     frame=section:Case workflows and processes of this model
     state=the demonstration model record showing the Case workflows and processes of this model panel with the diagram of its case workflow and processes and the collapsible case workflow cards, above the approval binding panel
     conveys=a model is seen with its case workflows and every process attached to them, and its approvals are bound to a process in the same place
     alt=The model record with a Case workflows and processes of this model panel showing the diagram and tables of case workflow items and the approval binding below{% endcomment %}

![The model record with a Case workflows and processes of this model panel showing the diagram and tables of case workflow items and the approval binding below](process-model-workflows.png)


A model can hand the approval of its changes (maker-checker) to a process. Open the model and find the *Decide with a
process* panel for approving a change to the model, type `approval-review` (or your own key) and switch it on. The process
must reach a `jube.approval.approve` step, because a change sent to a process that could never approve it is refused when
you save the binding, and every `jube.approval` step needs an error boundary like the other error-handled topics.

A person sends a change to its process from the approval page (`POST /api/EntityApprovalProcess/Start`), which starts one
instance per entity version (the business key is `approval:<kind>:<entityId>:<version>`, so sending the same version twice
finds the instance already running). The process receives `approvalKind`, `entityId`, `version`, `modelId`, `maker`,
`requester` and `requiredApprovers` as variables.

- **`jube.approval.approve`** does not trust the diagram. It checks that the change belongs to this instance, then takes
  the distinct people who completed a task of the instance, drops the maker and anyone without the approval permission
  (44), and requires at least the binding's `RequiredApprovers` (and the tenant's `ApprovalsRequired`). It then records an
  approval **as each of those people** through the ordinary approval service, so every rule of ordinary approval still
  holds: a stale version is refused (`DecisionStale`), an approval already recorded is skipped, and a redelivered step
  finds nothing left to do.
- **`jube.approval.reject`** records a rejection as the last qualifying reviewer, with the reason the reviewer typed
  (`<task>_reason`) as the note.

**Allow the ordinary buttons beside the process** is the binding's `AllowOutside`, on by default. Switch it off and the
ordinary Approve and Reject refuse with the name of the process, so the process is the only way. The overlay is only
available to an approval binding. Approval tasks appear in *My tasks* with Approve and Reject and the name of the change
in place of a case number.

## Asking a person: user tasks

A user task has a **form key** of the shape `jube-case-form:<form guid>` and **candidate groups**, which are role
names. The form is a Case Workflow form; the person who completes the task submits it through the normal case form
service, so every validator and permission still applies. The form shown is always the form's current version when the
task is opened.

### Task policies

Properties on a user task, written as `camunda:property` elements, set rules the platform enforces:

- `jube.differentPerson` = `true` keeps whoever completed an earlier task of the same instance from completing this one.
- `jube.due` = an ISO duration (`PT4H`, `P2D`) sets a due time counted from when the task is created. A task past its due
  time shows as **Overdue** in *My tasks*, writes one high-priority bell notice to the people who can complete it, and emits
  the *process task overdue* event (16), which a hook can start a process from.

A reviewer who completes a task by approving or rejecting it sets the variables `<task>_outcome` and `<task>_reason`, which
a gateway can test: `${!empty review_outcome && review_outcome == 'reject'}`.

Claiming a task of a case locks the case to the claimant. With `ProcessTaskIdleReleaseMinutes` above 0, a claim idle for that
long is released and the case lock given back; 0 leaves claims alone. A person with permission 84 can **reassign** a task to
another user, with a mandatory reason.

## Decision tables

A business rule task can call a DMN decision table by reference. Use this when routing depends on a table a risk
owner can read, for example "which role reviews a case of this priority and amount".

## Authoring checklist

- Give every automatic step an error path.
- In a process that decides a close, give the reviewers a task before `apply`; an `apply` with nobody else's approval raises `decision_not_approved`.
- Use hooks with one instance per key unless you really want one per event.
- Keep the diagram to what Jube can do; if you need a step that does not exist yet, ask for it to be added to the library rather than working around the guard.
- Start with a hook that is **disabled**, test the process with Start on the instances page, then enable the hook.
