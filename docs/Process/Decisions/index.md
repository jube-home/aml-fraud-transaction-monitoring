---
layout: default
title: Decisions
nav_order: 4
parent: Processes
---

# Decisions

Each entry gives the decision, the reason and the alternative that was rejected, so a later reader can tell a deliberate
choice from an accident. Entries marked **planned** are agreed but not built.

## Built

**A stock engine, not a home-grown one.** Jube talks to Fluxnova over its REST API and contains no process engine.
*Reason:* a process engine is a large, security-sensitive product; BPMN and DMN are standards with editors, and the
engine's maturity is not something to rebuild. *Rejected:* embedding an engine library in Jube (couples releases and
puts the engine's script runtimes in Jube's process) and writing a small bespoke engine (permanent maintenance and no
diagram tooling).

**A deployment guard in front of the engine, with an allow-list.** Every definition is checked on submission and on
approval, and only the guard's output type can be deployed. *Reason:* the engine can run scripts and Java by design;
the only safe default is that a definition may use nothing Jube has not named. *Rejected:* a block-list of dangerous
constructs (always one behind) and relying on the engine's own sandboxing.

**Definitions need a second person.** A definition is submitted by one person and approved by another, with the hash
of the checked text compared at approval. *Reason:* a process acts on cases as a user; changing what it does is as
sensitive as changing a rule. The catalogue uses its own self-contained maker-checker because the shared approval
framework is built around model children. *Open:* whether to converge the two later.

**Hooks are the only door.** Events reach a process only through a hook, and a hook can map only the variables an
event declares. *Reason:* one place to read "what starts what", and a diagram never receives more of a case than it
needs. *Rejected:* letting a diagram query cases itself.

**Events go through an outbox.** An event is recorded in Jube's own database and delivered to the engine afterwards,
with retries and dead letters. *Reason:* a case change must never wait for, or fail because of, the engine.
*Rejected:* calling the engine inside the case operation.

**Every emission is recorded, as searchable JSON.** *Reason:* the emitter must not break a case operation, which means
it must swallow its own failures; recording them (with a code, never error text) means nothing is lost without a trace.
*Rejected:* a retry queue for failed emissions, for now: the record holds enough to replay by hand, and deep retry
was deliberately left out. There is no purge yet.

**Steps act as the definition's run-as account, with that account's permissions.** *Reason:* a process must not be a
way to do more than a person could. *Rejected:* acting as the system, with its own wider rights.

**The run-as user may hold nothing the submitter does not (decided 2026-11-19).** *Reason:* the maker-checker rule alone let a person with the authoring permission name an administrator as the run-as user, and the approver was not asked to compare permissions. Submission and approval now both require the submitter to hold every permission of the run-as user, and the approver must still be a different person. Library processes installed by the system are exempt. *Rejected:* flagging service accounts, which Jube has no concept of.

**Processes on a case follow the case's role scoping (decided 2026-11-19).** *Reason:* a holder of permission 82 could start, search or see offers for a case their workflow and status roles hide on the Cases page. Starting, searching, offers and case states now apply the same workflow and status roles; a case the roles cannot see is reported as not found. A business key that is not a case behaves as before.

**Manual and tool starts are capped like hooks (decided 2026-11-19).** *Reason:* an approved process that starts itself could fork without limit. Each process has a per-minute and a running-instance ceiling for a tenant (`ProcessManualMaxStartsPerMinute`, 60, and `ProcessManualMaxConcurrentInstances`, 200); a start over either is refused with a generic message, and repeating a request that already started something is never refused.

**A step's outcome is recorded before it is reported.** Redelivery replays the ledger; an unknown outcome fails for a
person. *Reason:* a retry must never send a second email or close a case twice.

**The engine keeps its tables in their own schema of the Jube database (decided 2026-11-18).** The compose quickstart runs the engine, as the container `fluxnova`, against the Jube Postgres database with `currentSchema=jubeprocess`, which a migration creates. *Reason:* a second database is a second thing to provision, back up, monitor and secure, and for the owner that is a heavier cost than the separation it buys. *Consequences:* the engine's tables (`ACT_*`) sit beside Jube's but in a schema of their own, and the engine connects with the same Postgres account as Jube, so a deployment that wants the engine kept apart should give it its own database and role by changing `SPRING_DATASOURCE_URL`, `SPRING_DATASOURCE_USERNAME` and `SPRING_DATASOURCE_PASSWORD`. *Earlier decision, reversed:* a separate database and role for the engine.

**Host services live in `Jube.Service`; `Jube.Process` holds only what is specific to the engine.** The original plan
kept the host services in `Jube.Process`, depending on abstractions alone. *Reason:* they need the repositories and the
tool binder. *Cost:* that project is no longer free of Jube's data layer.

**Tasks are a panel on the Cases page, with a server-written bell notice.** *Reason:* tasks are the daily work of analysts,
and a case is worked in one place, so the Cases page lists what is waiting and links to the case; a small page remains for tasks without a case. A sweeper writes an ordinary user notification per person in the role, once per
task, and resolves it when the task is claimed by someone else or completed. *Rejected:* a count computed in the browser
(it was a stand-in: it could not say which task, could not reach people who had the page closed, and was recomputed by
every open tab), and an engine-side listener (Java in the engine, which the design forbids). *Cost:* a notice can lag a
task by up to the 30 second sweep.

**The catalogue is the source of truth and is reconciled.** A reconciler re-checks approved definitions with the current
guard (suspending any that fail) and redeploys any the engine has lost. *Reason:* approval must not be a one-off check
that ages, and an engine rebuild must not silently lose definitions. *Rejected:* checking only at approval, and treating
the engine's database as authoritative.

**A process is attached to a form, macro, status or action from the entity, through a binding.** The setting is made on the
entity's own page, beside its other settings, and is elective. It is stored in a side table keyed by the entity's stable
guid, so the versioned entity tables (and their copy-on-version, import and export) are untouched, and it maintains one
managed hook, so the outbox, the starter, rate limits, the emission record and the loop guard all apply unchanged.
*Reason:* the owner's rule that process behaviour is set up on the entity like a web hook, without risking the versioned
entities. A bound form, macro, status or action starts one process per use. *Rejected:* a process column on each entity (it
touches versioning and every entity screen), and a separate hook screen for forms (two places for one idea). An earlier
version of this feature tied a hook directly to a form's guid; it was replaced by bindings.

**Eight case actions can be decided by a process, each bound where it belongs.** A binding has a *decision* as well as an
entity: 0 starts a process when the entity is used, otherwise 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold
refusal, 6 form, 7 macro, 8 note. Close, reopen and the two hold decisions are bound on the Case Workflow, because they are not
tied to a status or form; a status move is bound on the status moved into (so escalation is covered), a form decision on
the form, a macro decision on the macro and a note decision on the Case Workflow Action the note is filed under. One binding per entity and decision, so a Case Workflow can decide several
actions with different processes, and a form can both start a process and be decided. For a bound action the service stores
a decision request, starts the process and leaves everything untouched until the process ends in `jube.decision.apply` or
`jube.decision.reject`. *Reason:* the owner's rule that a process should be able to take a decision through to a final
state, proved first on close and then extended to every Decide method that changes something. *Rejected:* a binding on the
closed status for close (a close need not change the status), a separate "mode" per entity kind (it could not express
several decisions on a workflow), and a process that does the action itself with a `jube.case.*` step (that step passes
through the same gate and would only raise a second request).

**The gate is in the service that performs the action, so no path can go round it.** The check sits inside the case
update (close, status move, reopen), the payment hold service (release, refuse), the form entry service and the macro
execution service: the page, the API, Ask Jooby tools, a process's own `jube.case.*` step and bulk close all call them. A caller that does not
know about decisions gets a *pending* result (HTTP 202 for the API, a skipped case with a clear reason for bulk close, a
refused step for a process) and never believes the case was closed. Only the apply step can call the ungated update, and
a test lists every file that defines or calls an ungated apply so a new one cannot be added unnoticed. One deliberate exception:
a form completed as a task of a running process is not held, because it is that process's own step and holding it would
deadlock the process.

**If the process cannot run, the close is refused, never made directly.** *Reason:* an outage must not become a way
round a review. The analyst is told, nothing changes, and a failed request is recorded. Removing the binding is the
administrator's way to close without a process. *Rejected:* falling back to a direct close with an audit entry.

**The process decides, the service applies.** `jube.decision.apply` re-checks everything itself: the request is still
pending and belongs to this process instance, the case's status and closed state are unchanged since the request, and at
least one person other than the requester, holding the case permission, completed a task of this instance. A diagram can
raise the number of approvers and never lower it below one. The close is made as the requester, so the history looks
like a direct close, and the approvers are recorded on the request. A case that changed fails the request, not the
case; too few approvers raises a modelled error so the diagram can send it back.

**The requester keeps the case lock while a request is pending, and claiming a review task does not move it.** The
owner's rule that claiming a task claims the case is kept for every other case; for a case with a pending decision the
lock stays with the requester, who would otherwise be locked out of their own request. Only a request of the same kind
blocks another; a second close while one is pending reports the first.

**The request and its picture are shown to anyone who can see the case.** The case page lists every decision request
with who asked, who reviewed, the reason and, on demand, the process diagram with progress. It is gated by case
visibility and permission 1, not by the process permissions, because the analyst who asked and the supervisor who
reviews must be able to see where a request stands without being given the ability to see every process. *Rejected:*
sending analysts to the process instance page (it needs permission 82 and shows every instance), and an Ask Jooby tool
for it (the list and get tools already exist and the diagram is a picture).

**A process can hold a case until it finishes, by a policy on the hook or binding that started it.** Policy 1 blocks
closing, policy 2 (status bindings only) blocks leaving the status. The check is in the case update beside the checklist
gate, and asks the engine about each holding instance at that moment, so no background job has to keep a run record
current and the hold lifts the instant the process ends. If the engine cannot be asked the hold stays (fail closed), for
the same reason an unavailable decision process refuses the action. The override is an administrator **cancelling the
instance** with a reason, recorded on it; the existing checklist override was not reused because it is specific to checklist
items. *Rejected:* a run table with a refresher (more state to go stale, and the engine is the source of truth), an
informational policy (the case page already lists running instances), and letting a deciding process hold a case (the
decision request already blocks the same kind of action).

**A decision can expire, in the binding or in the diagram, and the requester is told when it ends unapplied.** A binding's
*expire after (hours)* stamps each request and a one-minute sweeper expires it and cancels the instance; a
`jube.decision.expire` step does the same from a timer boundary when the deadline depends on the case. Expired is a state of
its own, not Rejected. A rejected, expired or failed request, or one withdrawn by someone else, raises a bell notice to the
requester; applied needs none and a requester withdrawing their own request needs none. *Rejected:* one expiry mechanism
only (the diagram cannot know a tenant-wide deadline, and the sweeper cannot know a per-case one).

**A reviewer's decision reaches the process as an outcome and a reason.** Completing a task can carry a short outcome word
and a reason, which become `<task id>_outcome` and `<task id>_reason` variables, and a task that belongs to a decision
request shows Approve and Reject. Without this a diagram had no way to reject: the only exits were an approval, expiry or
the requester withdrawing. *Rejected:* a bespoke reject endpoint (it would work only for decisions, while an outcome on any
task also serves routes a designer invents), and reading the decision from a form field (it would need a seeded form for
every workflow).

**Jube ships a library of ready-made processes, installed by the reconciler, approved as `Administrator`, with every
binding off.** Today it holds `decision-review`, which serves all eight kinds of decision. The installer, not a migration,
does the work, because the guard has to inspect each definition and a migration cannot call it, and because new tenants
created after a migration would otherwise be missed. It never overwrites a key a tenant already has, so cloning and editing
is safe. The close binding it creates in the demonstration workflow is installed switched on, so the feature can be
seen working without any switch being thrown. *Not done:* the other library processes sketched in the plan (escalate on breach, request
information, four eyes with two named reviewers). They need routing the library cannot yet express without a tenant's role
names, and the two-reviewer form needs the number of approvers set per binding.

**A Case Workflow Action is a binding kind, and adding a note under it can be started from or decided.** An action is the
category a note is filed under, so it is bound by the action's stable guid like the other entities: decision 0 starts a
process when a note is filed under it (event 4, which now carries `actionId` and `actionGuid`), decision 8 holds the note
until a process approves it. The held note's text stays in the decision request and is not passed to the process as a
variable, because process variables are kept in the engine's history. *Consequence:* a note held for review has no id yet,
so attachments cannot be added to it; the note dialog tells the person their attachments were not sent and to attach them
once the note exists. *Rejected:* binding on the note priority (it is not a category of work), and passing the note text as a
variable (it would copy case content into the engine).

**The library is seven processes, installed approved, with only the demonstration close and model approval bindings switched on.** `decision-review`, `decision-two-reviews`,
`approval-review`, `escalate-on-breach`, `request-information`, `triage-new-case` and the `review_routing` decision table
are installed approved into every tenant. The two-reviewer process relies on the binding's *Reviewers needed* (1 to 10),
which the step enforces whatever the diagram says. The demonstration workflow gets a close binding that is switched on and disabled reopen, hold release
and hold refusal bindings and two disabled hooks and one enabled message hook (*Information received*, a note added to a case wakes a waiting *Request information* process), and the demonstration model an approval binding that is switched on (decided 2026-11-18, because the owner could not otherwise exercise a four-eyes review on the demonstration data, which also seeds a second user, Reviewer, and prepared cases keyed PRC-). *Reason:* the
product feels process-rich in the designer and the demonstration, and a first start shows a review working, while every other binding and hook changes no behaviour until something
is switched on.

**Approval of a model's changes can be taken by a process (built).** Model is a binding kind with decision 9. A person
sends a change to its process (one instance per entity version); the `jube.approval.approve` step records an approval as
each distinct reviewer other than the maker who holds the approval permission, through the ordinary approval service, and
`jube.approval.reject` records a rejection with the reviewer's reason. *Allow the ordinary buttons beside the process* is on
by default; switching it off makes the ordinary Approve and Reject refuse with the process's name. It is per model, never
per kind of entity.

**Tasks have a due time, a different-person rule, idle release and reassignment (built).** *Reason:* the plan wanted
approvals and reviews with service levels. A notice is written once per overdue task (bell kind 11, event 16), and the
notice for a whole role is written once and then resolved when someone claims the task.

**The map lists every status, form, macro, action and hook.** The Process map page and the model panel show the whole
arrangement, with a filter for only the items that have a process, because a designer needs to see what has nothing
attached as much as what has. The diagram above the list draws only the connected items so it stays readable.

**The Docker quickstart switches the feature on (decided 2026-11-18).** The compose file starts the engine and its database
and sets `EnableProcess`, so a first start shows the product with processes available and the ready-made library
installed, with only the demonstration close and model approval bindings switched on. The code default stays False because a bare deployment has no engine to reach.
*Decisions taken at the same time:* the model response elevation hook is not a process host yet; the completion policies
that ship are none, informational and blocks closing; the per-entity process setting is the primary entry and the
tenant-level event hook stays beside it; and a role is told about a task once, then only the person who claims it.

## Agreed, planned, not built


**Nomenclature: *process* for everything new, *workflow* stays the Case Workflow.** Code, tables, screens and
documentation for this feature say *process* (with *Bpmn* or *Dmn* only where the notation itself matters), and
*workflow* keeps its existing meaning, the Case Workflow. *Reason:* the word was briefly going to move to the new
feature, but the feature is reached through forms and never presents itself as a workflow, so renaming roughly thirty
tables, the API routes and about 190 tool names would have bought nothing a user can see. *Rejected:* renaming the Case
Workflow (a very wide change for no visible gain, with tenant SQL to keep working), "Case Entity" (*entity* already
means the entity analysis model, entity risk and entity resolution), and "BPMN" as the general term (it is only the
notation; decision tables, hooks, tasks and emissions are not BPMN, and the engine itself says *process*).

**A form is the single way into a process.** Macros, actions and status changes reach a process by opening or
submitting a form. With the engine off, or no process chosen, the form is exactly
today's form. *Reason:* one concept for analysts and designers, and a clean fallback. *Rejected:* a separate process
picker on every host.

**A process is attached to an action on the entity itself, and is elective.** Like a web hook, the setting lives on the
status, form, macro or action it concerns, beside its notification and web hook fields, and does nothing until filled in.

**Approval can optionally be driven by a process, per model.** The existing Approve and Reject buttons stay and keep
working; choosing an approval process is purely additive, and a second setting, *Allow approval outside the process*
(on by default), keeps the buttons usable. The final step still verifies that enough different approvers, none of them
the submitter, each holding the permission, approved the exact version, so a diagram can add rigour and can never
lower the minimum. Definitions themselves are always approved by a person.
*Rejected:* per entity kind (too broad), and a process whose own approval is by process (circular).

## Known gaps

Kept honest so nobody plans around them: actions the system takes on its own, without a person asking, are not held; attachments cannot ride
with a note that is held for review; there is no expiry
without a timer in the diagram; agent steps and the step library are not executable; hooks have no second-person approval; the engine contract tests do not run in CI without an
engine.
