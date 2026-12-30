---
layout: default
title: Maker Checker
nav_order: 6
parent: Security and Governance
grand_parent: Concepts
---

# Maker Checker

Jube loads model configuration into the invoke engine from the database, filtered on `Active`. Maker checker separates
the changing of configuration from the releasing of it, which is to say that a maker edits, a checker approves, and only
approved configuration reaches the engine. Every change is recorded as a version, and the version history is available
for every approvable entity.

The engine loads a model as one immutable snapshot. A change becomes live when a checker approves it, and the next
synchronisation cycle publishes it, henceforth no one needs to trigger a synchronisation by hand.

The purpose is the one familiar from the payment of money: no single person should be able to change what the system
decides about customers, whether by mistake or by design, without a second person having seen the change. The terms used
throughout are as follows:

| Term            | Meaning                                                                                                                                                              |
|-----------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Maker           | The user who creates, changes or deletes a piece of configuration.                                                                                                   |
| Checker         | A different user, holding permission 44, who approves or rejects what the maker did.                                                                                 |
| Version         | Each save of a record is a new version, numbered from 1. The record as it stands in the database is the Current version.                                             |
| Approval        | A recorded decision by a checker upon one version of one record: approved or rejected. A version with no decision is awaiting approval.                              |
| Running version | The version the engine is using, being the newest version that has been approved. It is also called the effective version, and it may be behind the Current version. |
| Approval cycle  | The passage of one change from being made to being approved, rejected, resubmitted or retracted.                                                                     |
| Synchronisation | The engine taking up what has been approved, which it does of its own accord within seconds of an approval.                                                          |

## An example

The simplest case, carried through, is a change to one Activation Rule of the default model, with `ApprovalsRequired` at
its default of 1.

1. The rule stands at version 1, approved. Its Approval section reads Approved, Current version 1, Running version 1.
2. A maker opens the rule, changes it and saves. The Approval section now reads Awaiting approval, Current version 2,
   Running version 1, Approvals 0 of 1, and the hub card of Activation Rules shows a badge of 1. The engine continues to
   run version 1 exactly as before, and transactions are decided by the old rule.
3. The maker is not offered Approve. A checker opens the same rule, or expands it under Waiting for you on the Models
   page, reads What changed, and clicks Approve.
4. The Approval section reads Approved, Current version 2, Running version 2, Approvals 1 of 1, with the decision in the
   Approval history. Within some ten seconds the engine has taken up version 2, and transactions are decided by the new
   rule.

Had the checker clicked Reject at the third step, the state would read Rejected, the Running version would remain 1, and
the maker would choose between Resubmit, to put the same change forward again, Retract, to abandon it and return the
record to what it was when last approved, or a further edit, which makes a new version and begins again. It can be seen
that at no point does an unapproved change reach a transaction, and that the gap between the Current version and the
Running version is the whole of what a checker is asked to judge.

## Where it lives

Maker checker has no page of its own, rather it is present wherever an approvable entity is administered, in the common
manner described in [Child Objects](../../Navigation/ChildObjects/index.html):

| Surface         | What it offers                                                                                                                                                                                                                                                                                                                                                                                                                       |
|-----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Hub card        | Navigating through the menu to Models and opening a model, the hub card of each type of child object carries a warning badge with the number awaiting, shown only where children are awaiting approval.                                                                                                                                                                                                                              |
| List heading    | The heading of a list of children carries the totals: the number in total, active, locked and awaiting approval.                                                                                                                                                                                                                                                                                                                     |
| List row        | In the list of children of a model, the Approval column marks each row that is waiting with a warning pill, Awaiting approval or Deletion awaiting approval, and a List or Dictionary having values of its own waiting with Values awaiting followed by their number. Clicking a pill opens the record. The number on the hub card is the number of pills in its list, the values of Lists and Dictionaries being counted with them. |
| Record          | The record step carries the approval state of the record alongside its version, and the Approval section sits beneath the form.                                                                                                                                                                                                                                                                                                      |
| Values panel    | For Lists and Dictionaries, each value carries its own state and its own Approve, Reject, Resubmit and Retract, with Approve all pending for the whole panel.                                                                                                                                                                                                                                                                        |
| Waiting for you | A card of the Models page, in which every change awaiting approval is reviewed and decided, each row expanding in place.                                                                                                                                                                                                                                                                                                             |
| Override        | Overrides awaiting approval are decided in the row on the Overrides tab of Models, or in the Waiting for you panel, as described in [Activation Rules Override](../../Configuration/Models/ActivationRulesOverride/index.html).                                                                                                                                                                                                      |

There is no tree of entities, and no colouring of entities by state, in the user interface. The state of a record is
instead given in words, as one of the following:

| State                      | Description                                                                             |
|----------------------------|-----------------------------------------------------------------------------------------|
| Awaiting approval          | Created or changed, and not yet approved. The engine continues with the version before. |
| Approved                   | The current version has been approved and is taken up by the engine.                    |
| Rejected                   | The checker rejected the change. The maker can resubmit or retract.                     |
| Deletion awaiting approval | Deleted by the maker, and still in use by the engine until the deletion is approved.    |
| Deletion rejected          | The checker rejected the deletion.                                                      |
| Deleted                    | The deletion has been approved.                                                         |

### The Approval section

The Approval section shows the state, alongside the following:

| Element          | Description                                                                                                                                                                                                                                              |
|------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Current version  | The version of the record as it stands in the database.                                                                                                                                                                                                  |
| Running version  | The version the engine is running, which is the effective version described below, or Not running yet.                                                                                                                                                   |
| Made by          | The user having made the current version.                                                                                                                                                                                                                |
| Approvals        | The approvals recorded against the number required, for example 1 of 2.                                                                                                                                                                                  |
| Approval history | One row for every version, newest first, with its Version, Change, Decision, By, When, Checker note and Return note. A version that was replaced before anyone decided it reads Superseded. Each row expands in place, as a row of Waiting for you does. |

The Change of a version is one of Created, Update, Deletion, Restore, Retracted or Resubmitted. Expanding a row of the
Approval history shows what that version changed. For a version awaiting a decision the expansion begins with the
Decision card, in which the checker may enter an optional note, then Approve or Reject. For a rejected version the
expansion begins with the card Resubmit or retract, in which the maker may Resubmit or Retract, and a note may be
returned with either. Approve is not offered to the maker of the change.

The card **What changed** is the same in the Approval history and in Waiting for you, and every approval panel (a
process definition and a case suppression among them) has the one history list. It states which earlier version the
change is read against, which is the running version for a version newer than the running one, and otherwise the version
before. It then lists only the fields that differ, by their labels and not their property names, as the Earlier version
against This version, with an enumerated value or a lookup shown by its name; a value is never cut short. For a Builder
or Coder rule it also shows the script as lines, those removed marked with a minus sign and those added with a plus
sign, read only, with two unchanged lines about each change. The difference is worked out once by the server, by the
`Changes` operation of the EntityApproval endpoint, for the version asked of it, current or superseded, against the
version asked of it, and the card only draws what it returns. The caller needs permission 44 or 45 or the permission to
view pending approvals, and a record of another tenant answers not found. A first version reads Created in this version,
so there is nothing earlier to compare with., a deletion reads This version deletes the record., a restore reads This
version restores the record. and lists what differs, and where no visible field differs it reads No visible field
changed. Where the changes are not available to the user it reads The changes could not be loaded.

{% comment %}SHOT id=concepts-maker-checker-approval-section
     route=/models
     steps=open-default-model, open-hub:Activation Rules, open-first-row, scroll-to:Approval
     frame=record
     state=an Activation Rule of the default model with an edit awaiting approval, ApprovalsRequired being 2, showing the Approval section with Awaiting approval, a Current version one ahead of the Running version, Approvals reading 1 of 2, and the Approval history with one approval recorded
     conveys=the approval of a record is decided beneath its form, where the version in the database is set against the version the engine is running
     alt=The Approval section of an Activation Rule showing its state as Awaiting approval, the current and running versions, one of two approvals recorded and the approval history{% endcomment %}

![The Approval section of an Activation Rule showing its state as Awaiting approval, the current and running versions, one of two approvals recorded and the approval history](concepts-maker-checker-approval-section.png)

### Held payment decisions

[Release Hooks](../../Configuration/Models/ReleaseHooks/index.html) are approvable configuration like any other child of
a model. A request to release or refuse a held payment outside a case is approved by the same rules, and is the one kind
where the last approval acts at once: it calls the payment system. It is approved or rejected only on
the [Held payments](../../Configuration/Models/HeldPayments/index.html) panel.

### Waiting for you

Navigate through the menu to Models. Above the list of models, the card **Waiting for you** lists every change awaiting
approval in every model, the changes of others first and your own after them, together with the process tasks waiting
for you. The card is shown to a user holding permission 44 or 45 (and to a user with process tasks), and only while
there is something in it. The columns are Model, Kind, What to do, Process, Due, Waiting since and Held by or made by.

Expanding a row reviews and decides the change in place. The expansion holds the Decision card, with an optional Checker
note, Reject, Approve and, for a List or a Dictionary having values of its own awaiting, Approve values, which approves
those values in one action and is answered with Approved followed by the number of values. Directly beneath it is the
card What changed, which lists the fields that differ from the running version, as described under The Approval section.
Beneath are the step of the approval process, where the model's approvals run through one (including Send for approval,
offered while the change has not yet been sent to that process), and the record itself with its properties and children,
folded under **Full record** until it is opened. The outcomes other than success are written within the card:

| Circumstance                                        | Message                                                                           |
|-----------------------------------------------------|-----------------------------------------------------------------------------------|
| The user may not view pending approvals (403).      | You do not have permission to view pending approvals.                             |
| The user attempts to decide without permission.     | You do not have permission to do that.                                            |
| The approval or rejection is refused by the server. | The reasons given by the server, or The Approve was refused. where none is given. |
| The values could not be approved.                   | The values could not be approved.                                                 |
| The pending approvals could not be fetched.         | The pending approvals could not be loaded.                                        |

Resubmit and Retract of a rejected change remain in the Approval section of the record, in the expansion of the rejected
version. [Model Integrity](../../Configuration/Models/ModelIntegrity/index.html) shows the dependency graph against
which each approval is checked, as described under Dependency pre-flight, and its findings include the following in
respect of approval:

* A pending approval is reported as information, as Changed and waiting for approval.
* An approved entity the engine has not loaded is a warning, as Not loaded by an engine instance, and so is a stale
  engine instance.
* An approved entity that depends on an unapproved one is reported as `DependencyOnUnapproved`, Uses an entity that is
  not yet approved.

{% comment %}SHOT id=concepts-maker-checker-waiting-for-approval
     route=/models
     steps=expand-first-row
     frame=section:Waiting for you
     state=the Models page with the Waiting for you card listing changes awaiting approval and one row expanded to show the Decision card and the record
     conveys=a change is reviewed and decided in one card, in place
     alt=The Waiting for you card with one change expanded to show Approve, Reject, a checker note and the record{% endcomment %}

![The Waiting for you card with one change expanded to show Approve, Reject, a checker note and the record](concepts-maker-checker-waiting-for-approval.png)

## What is approvable

Every entity the model synchronisation loads is approvable, as follows:

Model, Request XPaths, Svirfd, Inline Functions, Inline Scripts (the model-level wiring), Lists and List Values,
Dictionaries and Dictionary KVPs, Gateway Rules, Sanctions, TTL Counters, Graph Recall entities, Abstraction Rules,
Abstraction Calculations, Exhaustive Search Instances, Advanced Analytics instances, HTTP Adaptations, Activation Rules,
Response Elevation Ranges and Tags.

Force overrides are also approvable, at the model level (approval kind 22) and against a named Activation Rule (approval
kind 23). Only Force rows are governed, and a Suppress override stays outside approval. A Force override takes effect
only once approved, an edit to its Delete Expiry Date or its removal is a new version that needs approval while the last
approved version stays in force, and the maker of a version is the person who last changed it. The engine loads Suppress
overrides directly and Force overrides through the approved version only.
See [Activation Rules Override](../../Configuration/Models/ActivationRulesOverride/index.html).

The following are outside approval:

* Suppress overrides (the Suppress kind of override, and the Suppression a case worker makes against live traffic) are
  operational actions, not configuration changes. They take effect immediately and are not gated by approval. The Force
  kind is governed, as above.
* The global `EntityAnalysisInlineScript` is a program unit, compiled and deployed through the code release process.
  Wiring a global script into a model is `EntityAnalysisModelInlineScript`, which is approvable.
* Reprocessing rules and case workflow entities are not loaded by the model synchronisation, and it follows that they
  are not approvable. The engine therefore runs the text of a Reprocessing Filter as it was saved, without a second
  person having reviewed it. A change to the model approved while a run is in progress may also take effect for the
  records not yet replayed; that has not been confirmed by test.

## Approvals

An approval is a row in its own table, `EntityApproval`, never a flag on the entity. Each row records the kind, the
entity, the version, the state (approved or rejected), an optional note, and who decided and when.

`(kind, entity, version)` identifies a snapshot of a record. Each update writes the superseded row to the version table
and increments the version, so version *N* is the current row and versions *1..N-1* are version rows. An approval for
version 4 remains valid after version 5 supersedes it, which is to say that the approval never has to be re-keyed.

The following rules apply:

* Pending is the absence of a row, as only approved and rejected decisions are stored.
* A rejection blocks that version, and a rejected version never takes effect. The maker opens a new approval cycle
  either by an edit, which creates the next version, or by Resubmit, which puts the same change (a deletion included)
  forward again, unchanged, where the rejection has been explained and the maker still wants it approved. Where the
  maker agrees with the rejection, Retract abandons the change, restoring the record to its last approved version
  (undeleting it, if the rejected change was a deletion) without opening a new approval cycle.
* Several approvers can approve one version. The number of distinct approvers that makes a version effective is set per
  model and per kind of record, as described in Approvals required below, and each approver counts once.
* Self-approval is refused, as the approver must differ from the user who made the version. The one exception is the
  landlord tenant, where a user holding both the write and approve permissions may create a change and approve it alone,
  this being an operator privilege. The exception does not extend to a model override request made from a case, which no
  one may decide for themselves, a landlord included
  (see [Working Case Suppression](../../Configuration/CaseManagement/WorkingCaseSuppression/index.html)).
* Approval and rejection are separate permissions from editing. Permission 44, Allow Approval, decides, and permission
  45, View Pending Approvals, lists what is waiting (as does permission 44). Approval is one role for every kind, not
  one per kind.
* A version that is already in effect cannot be rejected. The live rule stays live, and the refusal says so. A version
  that is not yet live can be rejected.

## Approvals required

The number of approvals a change needs is a whole number from 0 to 10, resolved for the model the record belongs to and
the kind of record, in this order:

| Order | Source                                                                             | Meaning                                                                                                                                                                                                                                                                                                                                            |
|-------|------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1     | The model                                                                          | A model may state its own number for each kind of record: Activation Rules, List values, model level overrides, Activation Rule overrides and so on. It is stated on the model record, so a change to it is itself a change to the model, waits for the approval the model needs, and is in force only once that version of the model is approved. |
| 2     | `ApprovalsRequired` followed by the name of the kind, in the Environment Variables | The number for one kind across the installation, for example `ApprovalsRequiredEntityAnalysisModelOverride`.                                                                                                                                                                                                                                       |
| 3     | `ApprovalsRequired` in the Environment Variables                                   | The number for every kind across the installation.                                                                                                                                                                                                                                                                                                 |
| 4     | Otherwise                                                                          | 1.                                                                                                                                                                                                                                                                                                                                                 |

A number that is absent, or cannot be read, resolves to 1, never to 0. The number 0 is only ever a deliberate choice, by
a model or by the installation, and an Environment Variable means 0 only when it is written as exactly `0`. A number in
the Environment Variables may carry spaces or a plus sign, and a number above 10 is taken as written, never lowered.

Where the number is 0, a change of that kind is approved as it is saved. One approval is recorded in the name of the
maker, marked as needing no approval, so the history of the record still shows who made the change and that nobody was
required to check it. Changes saved by a route that does not approve at once are approved within a few seconds by a
background job. A request to release a held payment is the exception, in that it is approved only as it is made.

Each recorded approval carries the number that was required when it was given. A version that reached its number stays
approved if the number is raised later, and a version still waiting is held to the highest number recorded against it.
Lowering a number does not approve what is already waiting, and a model refuses to lower its number for a kind while
changes of that kind are awaiting approval on it.

The Environment Variables are in the hands of whoever administers the installation, and a number set there is not itself
subject to approval. An installation that relies on Maker Checker should treat those settings, and the membership of the
roles that may change a model, as part of its control.

## Effective version

The engine runs, for each entity, its effective version, shown in the Approval section as the Running version. This is
the newest version that has reached the approvals required of it and has no rejection against it. It follows that:

* The current version runs when it is approved.
* Otherwise the newest earlier approved version runs, such that an edit that is not yet approved leaves the last
  approved version running.
* An entity that has never been approved does not run.

Resolution is set-based. The engine reads, for each kind of entity in a model, the approval rows for all of its entities
in one query, then the current rows and the matching version rows. It never resolves one record at a time.

## Deletes, inserts, values and imports

A delete is a pending change. Deleting writes the pre-delete row to the version table and increments the version, as an
update does. The entity keeps running at its last approved version until a checker approves the deletion. An approved
deletion removes the entity from the engine and from the lists of the user interface, whereas a rejected deletion keeps
the entity running.

In the Approval history a change that follows a deletion version is shown as Restore, and a rejected deletion is
withdrawn with Retract. The lists of the user interface offer no record whose deletion has been approved.

An insert is invisible until approved. A new record is version 1 with no approval, so the engine does not load it until
a checker approves it.

List values and dictionary KVPs are approved per value. Each value has its own approval row, so the audit stays exact.
The Values panel of the List or Dictionary shows each value's State, its Approvals and who it was Made by, with Approve
and Reject for a checker. Approve all pending approves every pending value of a parent in one action, and values refused
on their own are reported and do not stop the others. The approval status of the values of a parent, as returned by the
API, lists pending values first.

The text of a List Value or Dictionary KVP is unique within its parent while it exists. A create or update, whether
through the API or a CSV upload, is refused if the same text is already live. The check follows the same rule as the
effective version resolution above, not the raw deleted flag: a value whose deletion is still pending, or was rejected
and has not been retracted or resubmitted, is still occupying the text. The same text becomes free to reuse only once a
checker actually approves the deletion.

Preservation imports are approved by the importer. An import stamps every entity it brings in as approved by the user
who performed it. This bypasses the second approver by design, because importing is a privileged administrative action,
and an import takes effect on the importer's authority, whatever number of approvals is required.

## Dependency pre-flight

A logical change often spans several entities, such as an abstraction rule and the activation rule that consumes it.
Each approval is checked against the dependency graph before it is recorded. The graph is built as it would be after the
approval, and the approval is refused when:

* It deletes an entity that an active rule uses (the message names the dependants).
* It approves an entity whose prerequisites are not yet approved (the message lists them in dependency order).
* It names a target that does not exist.

An inactive dependant does not block an approval. Warnings are shown and allowed.

Validation that depends on other entities is re-evaluated at approval, not trusted from the maker's save. The dependency
check is one such validation, and deletion safety and rule parsing are others.

## Synchronisation

Synchronisation is driven by a change-detection probe. Each cycle, for each tenant that is active and not deleted and
that holds at least one model that is not deleted or has a row in the synchronisation schedule (a tenant needs no
schedule row of its own), the engine reads a small set of scalars. The probe covers:

* The latest approval row for the tenant, across every approvable kind.
* The latest suppression change.
* The earliest future expiry of a suppression, list value or dictionary KVP, keeping in mind that a passing expiry is
  itself a change.
* The exhaustive promoted-trial watermark, since models are promoted asynchronously by the trainer.
* The count and largest identity of live API keys for active users in the tenant, and of live model role grants.
* The count of active users whose role is allocated to a model, and the latest change to any of them. Issuing, revoking
  or re-granting a key or a role, or adding, moving or deactivating a user, is picked up at the next cycle.
* The scheduled synchronisation date.

When nothing has changed, the engine does only two writes, being its heartbeat and rule counter persistence. When
something has changed, it rebuilds the whole model and publishes it. The engine announces the start, the finish and the
failure of a synchronisation of a tenant on the service change stream, naming the tenant and carrying no data, so that
the synchronisation panel updates without being refreshed. The gate fires at most once per `ModelSynchronisationWait`
window (10 seconds by default), so approvals landing together produce one rebuild.

It follows that approval publishes: a change goes live at the next cycle after it is approved. The synchronisation
schedule remains available for deliberate bulk promotion, from Integrity under a model, in the panel Synchronise this
model, using Synchronise this model, or for every model of the tenant using Synchronise all models above the table of
models.

If reading the API users fails, the cycle fails. The error is recorded, nothing is published, and the watermark is not
recorded. The model stays pending and the next cycle retries. The previous snapshot stays live until the retry succeeds,
so a revoked key remains admitted for as long as the failure lasts.

Compiling a rule does not repeat for unchanged rules, as they reuse their cached assembly.

## Model snapshots

Each model is held as one immutable snapshot. It contains every collection that synchronisation owns: activation,
gateway and abstraction rules, TTL counters, sanctions, adaptations, exhaustive models, request XPaths, abstraction
calculations, inline functions and scripts, tags, lists, dictionaries, the suppression collections, and a generation
counter.

* Synchronisation builds the whole snapshot off to the side and publishes it with one atomic write per model. A reader
  sees either the previous generation or the next one, never a mixture of the two.
* Runtime state stays outside the snapshot, so it survives a cutover: counters, the cache, the message queues, the
  shared sanctions dictionaries, the abstraction rule cache and the active model registry. Rule counters carry forward
  from the outgoing generation.
* Readers outside an invocation, namely the exhaustive recall callback and the abstraction rule caching task, read the
  snapshot once.

Invocations read the live snapshot at each point they need a collection, not once at entry. A cutover that lands during
an invocation is therefore visible to the rest of that invocation, which can read two generations.

What an upgrade does to approvals is set out
in [Upgrading](../../GettingStarted/Upgrading/index.html#approvals-of-existing-records).

## Version history

Every versioned entity has a version history endpoint, from which the superseded versions of the Approval history are
drawn. Each endpoint checks the caller's permission and tenant on every call. An id the caller cannot see returns not
found rather than forbidden, so the endpoint does not reveal which ids exist in another tenant. Where the caller is not
permitted, the Approval section states that the approval history is not available.

Ask Jooby reads the same history. Every versioned area with a version history endpoint has one read tool, named after
the area with `ListVersions` (for example `EntityAnalysisModelActivationRuleListVersions`), held by the Inspector of
that area. It takes the numeric id of the object, not of one of its versions, and returns the newest 200 saved versions,
newest first, one row per version with the settings as they stood, the version number, who saved it and when. It applies
the permission and tenant check of the endpoint above, so an id in another tenant answers an empty list, and it returns
only the fields the page for the object shows: the stored password hash of a user, for example, is never returned.
Tenant versions are for the landlord only. No tool restores, approves or compares by choosing an old version: the
history is read only.

## Edge behaviour

* Inline script properties are not checked by the approval pre-flight. They carry no version and default to approved.
* The live dictionary of active models is updated by the synchronisation thread without a lock, and request threads
  enumerate it while that update runs.
* Counters carried forward at publish can miss increments made by invocations still running against the previous
  generation.
* List and dictionary content is outside the synchronisation watermark. A content change that writes no approval row and
  no schedule change is picked up at the next full synchronisation rather than by the gate.
* A bulk approval commits each item as it goes. If an item is deleted concurrently, the items before it stay approved
  and the call returns not found.
* Synchronisation steps other than the API user sync log and continue on error. The API user sync fails the cycle, so a
  tenant whose API user sync fails permanently holds up the other tenants in the same poll.
* Changing the Active, Response payload or Archive Key switches of an AskJooby Analytics instance needs permission 47,
  AskJooby Analytics Promote Model, and, as any update of an approvable entity, writes a new version that awaits
  approval.

## Consequences

* Configuration that has never been approved does not run. The back-fill makes this safe for existing installations.
* Approval is the moment of production change. A change cannot be scheduled to go live later, and holding an approved
  change is the way to defer it.
* A maker cannot approve or reject their own work, including in a single-user installation. A landlord is exempt and may
  decide their own changes.
