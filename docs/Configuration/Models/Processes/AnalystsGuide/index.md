---
layout: default
title: Analyst's Guide
nav_order: 1
parent: Processes
grand_parent: Models
---

# Analyst's Guide

When a process needs a person, it creates a **task** and waits. This guide shows how you find your tasks, how to
complete one, and how to see where a case stands in a process.

You need nothing new to work cases. If your administrators have not switched processes on, you will see none of this.

## Where your tasks are

There is no menu item for tasks. What is waiting for you is on the **Cases** page, in the **Needs your action** panel,
just above the approvals panel. It appears if your role holds the *Complete Process Tasks* permission and only while
something is waiting; with nothing to do the panel is not there. It refreshes by itself. The panel is a grid like the
one
on the case list, with the columns **Case** (the case key as a link), **What to do**, **Process**, **Due** (relative to
now,
with an **Overdue** badge when the time has passed), **Waiting since**, **Held by** (shown when someone else has taken
the
task) and an **Open** action. Overdue work comes first, then the earliest due, then the oldest; the grid shows ten rows
at a
time with a pager, so it stays compact however much is waiting, and the arrow beside the count collapses the panel.

Choose the case key, or **Open**, to open the case. You do the work there, from **Decide**, under **Next step**; the
panel
itself does not complete anything. The panel lists only work that is about a case. Approvals of changes to a model are
not shown here: they are on the
Models page, in a panel called **Waiting for you**, described under *Approving model changes from the Models page*
below.

{% comment %}SHOT id=process-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel shown as a grid with the columns Case, What to do, Process, Due, Waiting since, Held by and an Open action, an overdue row carrying a red Overdue badge and a row held by someone else saying who holds it
     conveys=everything waiting for the person is in one panel on the Cases page that shows what to do, which case it is on, which is overdue and who holds it
     alt=The Needs your action panel on the Cases page listing waiting work with the case key as a link, due times, an overdue row marked with a red badge and a row held by another person{% endcomment %}

![The Needs your action panel on the Cases page listing waiting work with the case key as a link, due times, an overdue row marked with a red badge and a row held by another person](process-needs-action.png)

When a task appears for your role the bell shows a notice, "A step needs your action: <task>", and selecting it
opens the case, or the *Tasks without a case* page when the task belongs to no case. Everyone in the role is told once.
When someone claims the task the notice disappears for everyone
else, and when the task is completed it disappears for the claimer too, so the bell only ever lists work that is still
open. A role is told only about tasks of processes its members are allowed to start.

**Due and overdue.** A task whose process sets a due time shows it in the panel. Once the time has passed the row
carries a red **Overdue** badge, and everyone in the role gets one bell notice, "A step is overdue: <task>", which opens
the case. The notice goes when the task is completed.

**Approvals of changes.** A task that asks you to approve a change to a model (a field, a list or other setup) shows
what is being approved in place of a case number, for example "Request XPath: amount version 1", and is worked on the
Models page. Approve or Reject, with an optional reason, records your approval or rejection through the normal approval
rules: you cannot approve a change you made yourself, and you need the approval permission.

## Completing a task

The work happens on the case. In the **Needs your action** panel, the case key on each row opens that case; there,
**Decide** then **Next step** completes it, as described under *Seeing where a case stands*. The page *Tasks without a
case* has an **Open** button for a task that is not about a case, such as an approval of a change, which shows the
diagram
with the step highlighted and the same form, Approve and Reject, or Done controls.

1. Open the task's case from **Needs your action**, or open the case directly.
2. In Decide choose **Next step**. The form, the decision buttons or **Done** appear in a window.
3. Submit. The form is recorded against the case in the usual way, and the process continues from where it waited.

A submission is safe to repeat. If your connection drops between pressing Submit and seeing the result, submit again:
the form is recorded once and the process advances once.

**Tasks that ask you to choose.** Some steps ask you to pick an outcome, for example *Cleared*, *Escalate* or *Defer*,
instead of
approving or rejecting. The window shows the outcomes as buttons to choose between, or as a list when there are more
than
three, with a box for a reason. The reason box says *required* when the outcome you chose needs one, and **Done** stays
unavailable until you have chosen an outcome and, where it is required, written the reason. What you choose is recorded
with
the step and decides what happens next.

If the task's form is not one your role can submit, or the case has been moved out of your role's reach, the page says
so and nothing is recorded.

## Approving model changes from the Models page

{% comment %}SHOT id=process-models-waiting
     route=/models
     steps=none
     frame=section:Waiting for you
     state=the Models page with the Waiting for you panel above the list of models shown as a grid with the columns Model, Kind, What to do, Process, Due, Waiting since and Held by or made by, one row expanded, listing a change to a model awaiting approval and a step a process is handling with its due time and a red Overdue badge
     conveys=changes to models that need the signed-in person's approval, whether ordinary or handled by a process, are in one panel on the Models page
     alt=The Waiting for you panel on the Models page listing a change awaiting approval with who made it, and an overdue approval step with a red badge{% endcomment %}

![The Waiting for you panel on the Models page listing a change awaiting approval with who made it, and an overdue approval step with a red badge](process-models-waiting.png)

Changes to models are approved by someone other than the person who made them, and the work that is waiting for you is
on the
Models page, not on the Cases page. Above the list of models, a **Waiting for you** panel appears while something needs
your
approval and is not there when nothing does. It refreshes by itself. It is a grid with the columns **Model**, **Kind**,
**What to do**, **Process**, **Due**, **Waiting since** and **Held by or made by**, ten rows to a page, and the arrow
beside the count collapses it. It lists two kinds of row, with overdue work first.

- **Changes awaiting approval.** If your role holds the approval permissions, each row says what is being approved, in
  which
  model, and who made the change. Your own changes are listed after those of others; the server refuses a maker who
  approves
  their own change. Expanding a row shows **Approve**, **Reject**, an optional note and the record, so you decide
  without
  leaving the list. The model name opens the model.
- **Approvals a process is handling.** If your role holds *Complete Process Tasks*, each step waiting on you shows its
  subject,
  the due time and a red **Overdue** badge once the time has passed. Expanding the row shows Approve, Reject and a
  reason.

## Claiming a task

A task that is about a case can be claimed. Claiming does two things at once: the task is held by you, and the **case is
locked to you**, exactly as if you had taken the case from the case page. Nobody else can complete the task or work the
case while you hold it. The panel shows "Held by <name>" on a task someone else holds.

- **Claim** on the task panel takes the task and the case. If someone else already holds the task, or the case is locked
  to someone else, you are told so and nothing changes.
- **Taking over a held case does not move a claimed task.** A supervisor with the Read Write Case Workflow permission
  can take a case from its holder from the Decide pane, giving a reason, and the previous holder is told. A task that
  holder claimed stays theirs, and the Next step tile of the case says who it is assigned to; reassign the task
  separately if it should move. Notes, files, research, tags and the diary never need the case to be taken: anyone who
  can see the case may add them.
- **Completing an unclaimed task claims it for you first.** You never need to claim as a separate step; claim
  explicitly when you want to hold a task before you start on it.
- **Release** gives the task back to the role and unlocks the case. Only the person who claimed a task can release it,
  or an administrator of process incidents, who frees the task even when the case lock belongs to someone else (a
  supervisor then breaks that lock from the case page in the usual way).
- A task held by someone else cannot be completed by you; the buttons are disabled and the panel names who holds it.
- A task with no case, such as an acknowledgement, can still be claimed; there is simply no case to lock.
- **Reassign.** Someone who holds the administer-incidents permission sees **Reassign** on the task panel: name the
  person,
  give a reason (required) and the task, and its case lock, moves to them. A task that is not about a case is reassigned
  the same way. The reason is kept with the claim.
- If your administrators set an idle limit, a claim that nobody has touched for that long is released by itself and the
  case
  lock is given back.

## Finding processes

Administration, then Processes, then Process instances is a search page for every process Jube has started, running or
finished. It needs permission 82 and shows only the processes you may start, and only on cases your roles can see on the
Cases page; a process on a case your roles hide is not listed, and you cannot start one on it. If a process has too many
instances running or started in the last minute, Start is refused and you should try again shortly.

{% comment %}SHOT id=process-search-page
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page with the Running, Completed and All chips each carrying a count, the filter bar, and the results table showing process, case, step, waiting on, age, due with an Overdue badge, started by and outcome
     conveys=any process can be found by process, case, step, who it waits on, age, due date or incident, and each row opens its instance
     alt=The Process instances page with state chips and counts, a filter bar and a table of processes with their step, who they wait on, age and due time{% endcomment %}

![The Process instances page with state chips and counts, a filter bar and a table of processes with their step, who they wait on, age and due time](process-search-page.png)

- **State chips** switch between **Running**, **Completed** and **All**. The number beside each chip is how many
  processes match the other filters in that state.
- **Process** and **Step** are chosen from the processes and steps that exist in the current results, with how many each
  holds.
- **Waiting on** finds processes waiting on **Me**, on **Anyone**, on **Nobody**, or on a named role or person.
- **Overdue only** and **With an incident only** narrow to the ones that need attention.
- **Business key**, **Case key** (the key value of the case, such as the account) and **Started by** are typed, then
  press **Search**. The two date ranges cover when a process started and when it ended.
- **Sort by** started, age, due or last change, and flip the direction with the button beside it.

Each row shows the step a running process is at, who or what it is waiting on (a role, a person, a timer, a message or
nothing), its age, its due time with an **Overdue** badge when it is late, and an **Incident** badge when a step has
failed. A finished row shows its outcome. A case name opens the case; **Open** shows the instance, its diagram and
history. **Load more** fetches the next page, and **CSV** or **Excel** saves the rows loaded so far.

The filters live in the address of the page, so you can bookmark a search or paste it to a colleague. The list is a copy
kept up to date by a sweep, so it can trail what the engine knows by up to about 30 seconds; the page says **As of**
with the time. A process that was started before the upgrade that brought this page fills in its step and waiting-on at
the next sweep. Acting on a task or an instance always asks the engine, so a lagging row never blocks you.

On the Cases list, the **Process** filter also offers **Waiting on others**: cases with a running process where nothing
is waiting for you.

## Seeing where a case stands

On the case page, the **Processes on this case** card is for reading: it never holds a button that acts on the process.
It answers two questions in order: what happens next, and where each process is up to.

When a task is waiting for you on this case it comes first as **Your next step**: the task name, a plain-language
instruction when the process designer wrote one, when it is due with a red Overdue badge when it is late, and who holds
it if someone else does. It ends with a reminder, "Do it from Decide: choose Next step."

Where a process is running only because a decision on the case is waiting for review, such as a close held for a second
person, it is not drawn as a card, because the Decide pane already holds that decision in full. It is one line instead,
naming the process and saying that it is the decision waiting in Decide, with a **Go to Decide** button that scrolls to
the notice. Where several running processes are of the same kind they are folded into one line with their number, for
example **Request information, 2 running**, with an Overdue badge where any of them is late, and the line opens in place
to the individual cards. The cards are ordered by how much they need attention, being those that are overdue first, then
those waiting for a person or a role, then timers, then replies and last those whose first step is still being prepared.

Under that, each process that is still running is one compact card with its name and one sentence about what it is
waiting for and who, for example "Waiting for the Reviewer role: Review the reply, for 3 hours", with an Overdue badge
when the wait is late. Select a card and it opens in place, without leaving the case, as a short list of where the
process is up to: the steps that are **done** with a tick, the step it is **Now** at, and the few steps that come next,
with the choices spelled out where the process is about to decide. Select any step in the list to read what it involves,
in the words the process designer wrote on that step in the process itself. A step the designer left without a
description shows a muted, generic sentence instead. When only one process is running and nothing is waiting for you,
its card is already open.

Processes that have finished or were stopped are not listed one by one. They sit under a single line, **Earlier
processes** with their number, which opens in place; each shows how it ended and how long ago, in words rather than a
timestamp. Two links at the foot of an open card are optional: **Show diagram** draws the process diagram with the
current step highlighted, and **Open the full process page** opens the process instance in a new tab so the case stays
where it was.

{% comment %}SHOT id=process-case-strip
     route=/cases
     steps=open-demo-case, open-decide-tile:Start a process
     frame=page
     state=the case page of the demonstration case with the Processes on this case card showing the running process as one compact card opened to its list of done, current and next steps and, when a task is waiting for the signed-in person, the Your next step block, and the Start a process lightbox opened from Decide with the list of approved processes by name and the Start button
     conveys=the case page names the next step for you and the Decide drawer is where you act on it or start a process
     alt=The case page with the Processes on this case card and the Start a process dialog opened from Decide listing approved processes by name{% endcomment %}

![The case page with the Processes on this case card and the Start a process dialog opened from Decide listing approved processes by name](process-case-strip.png)

**Doing the next step.** Open **Decide** on the case and choose the first tile, **Next step: <task>**. It opens a window
over the case with the task's form (the same case form you would open from the case page, with the same fields and
validation), or **Approve** and **Reject** with an optional reason for a task that asks for a decision, or a **Done**
button
for a plain task. Completing it takes the task for you if nobody holds it, and the case page shows the next state
straight
away.

**The case page keeps itself current.** You never need to reload the page to see a process move. When the process moves
on, for example because the customer replied, a timer ran out, another person completed or claimed a task, or a decision
was approved, refused or expired, the server tells every open page of that organisation and the **Processes on this
case** card and **Decide** update within a moment: the new **Your next step** appears, the card names who the case is
waiting for now, and a finished process moves under **Earlier processes**. If your connection drops, the page catches up
on its own as soon as it is back, and again when you return to the browser window. As a last safety net the card also
checks once a minute. When you want to check at once, select the small **Refresh** button (two curved arrows) at the
right of the heading of the **Processes on this case** card or of **Decide**; it shows a spinner while it fetches and
then the card shows the current state. The **Needs your action** panel on the Cases page and the waiting panel on the
Models page have the same button in their headings.

**Starting a process by hand.** With the permission to start processes, Decide has a **Start a process** tile when the
status the case is in offers at least one process. Which processes are offered is decided by a designer for each status,
with a default for the whole workflow; with none set up the tile is not there. Choose one by name, for example *Request
information*, and press Start. Some processes ask for a few details first: when the one you choose has a start form, the
form appears under the choice, for example the email address or addresses to tell for *Platform health review*, and
Start files it on the case and passes your answers to the process. If a value is refused, the form says why beside the
field and nothing starts; if the case's workflow does not have the form the process asks for, the window says so and
Start stays off. If the server refuses because that process is not offered in the case's status, the refusal names the
ones that are: the process starts with this case as what it is about, so its tasks and diagram appear on the Processes
card straight away. The processes that start by themselves, from a case event or from using a form, macro, status or
action that has a process attached, are set up by a designer and need nothing from you.

The cases list carries the same information: with the permission to see processes there is a **Process** column with a
**Process running** or **Waiting on me** chip, and a **Process** filter above the list to show only the cases where a
process is running or where something is waiting for you. The filter applies to the cases already loaded on the page.
When the process engine is down, slow or refusing the service account, the list still loads and shows each case's
process state, without the part that says something is waiting for you.

Select an instance to see its diagram:

| Marker on the diagram | Meaning                          |
|-----------------------|----------------------------------|
| Green outline         | A step that has completed        |
| Blue dashed outline   | The step the instance is at now  |
| Thick red outline     | A step that failed (an incident) |

The instance page also shows the steps in order with their outcome, so a supervisor can answer "why has this case
not moved?" without asking anyone to look at the engine.

## When an action needs review

Some actions can be sent to a review process: closing a case, moving it into a particular status, reopening it,
releasing
or refusing a held payment, submitting a particular form or running a particular macro. You do the action in the same
dialog and the same checks run, but the case does not change: it shows **Closing this case is waiting for review** (or
whichever action it was), with who asked and when, and nothing has changed yet. The reviewers pick the work up in Needs
your action. When they approve, the action is carried out with the history entries it would have had if you had done it
yourself. If they reject, nothing changes and the reason is recorded on the request. You can **withdraw** your own
request
while it is waiting, for example if you chose the wrong case.

You keep the case while it waits. You can still do other things to it, but not ask for the same kind of action again;
asking shows the request already waiting. If the review process cannot be reached you are told so and nothing is
changed;
try again later or ask an administrator.

A form you complete as a task of a process is never sent for review a second time: it is part of that process already.

A note filed under an action that needs review is held in the same way. Its attachments are not sent with it, because
the note does not exist yet: you are told how many were left out, and can attach them once the note has been added.

### What the notice says

While a request is waiting, the notice at the top of the case says more than that it is waiting. It names the process
that is deciding it, the step the process is waiting at, who must act there (anyone in a role, or one named person) and
for how long it has waited. It gives the date the request expires and says that if nobody has decided it by then it
expires and the case stays as it is; a request with no expiry says so. It also says that someone other than the person
who asked has to approve it, and names the people who can (the first ten, and how many more). Which of these you see
depends on who you are:

- If you can approve it, the notice says so and the **Next step** under Processes on the same page is the step to take.
- If you asked for it, the notice says someone else must approve it and who can. If you are the only person who could
  approve it, it tells you that it cannot be approved, because nobody can approve their own request: **withdraw** it, or
  ask an administrator to give the role to someone else. If nobody at all can approve it, it says that too.
- When the step waits for a timer or a message rather than a person, the notice names the step and says nothing about
  approvers.

When the request ends, the notice stays for two days as a short summary: approved and applied, rejected (with the reason
and who settled it), expired, withdrawn, or failed with a plain reason (the process could not be started, or the case
changed while it waited). Choose **Dismiss** to remove it sooner. Dismissing is remembered by your browser only.
Administrators see a link to every decision that is waiting (see Decisions waiting for approval in the Operators guide).

### Reviewing a request

{% comment %}SHOT id=process-decision-banner
     route=/cases
     steps=open-demo-case
     frame=page
     state=the case page of a case with a pending close request showing the decision banner that names the action, who asked, when and which process is deciding it
     conveys=a case with an action waiting for review says so on the page and names the process that is deciding it
     alt=The case page with a banner saying a close request is waiting for review by a named process{% endcomment %}

![The case page with a banner saying a close request is waiting for review by a named process](process-decision-banner.png)

If you are a reviewer, the request appears in **Needs your action** as **Decision on case N: closing this case** (or
whichever
action). Open the task, claim it if you like, type a reason if you will reject, and choose **Approve** or **Reject**.
You
cannot approve your own request: the process only applies it once someone else has approved. A rejection reason is shown
to the person who asked.

### When a request is rejected, expires or fails

You are told in the bell when a request you made ends without the action being made: **rejected** (with the reviewers'
reason), **expired** (nobody decided in time), **failed** (the case changed while it waited, or the action was refused
when it
was applied) or **withdrawn** by someone else. The notice opens the case. Nothing was changed, so you can ask again.

### When a process is holding the case

Some processes hold a case until they finish. If you try to close the case, or move it out of a status, and a process it
started is still running, you are told which one and nothing changes. Let it finish; the hold lifts as soon as it does.
If
it is stuck, ask an administrator of process incidents to cancel it.

### When a next step is still open

A case cannot be closed, or moved to another status, while a process still has a next step open on it, even one that
someone else holds. The Close confirmation and the Status lightbox show the same banner as for open checklist items,
listing each step with its process and, where somebody has taken it, who. Choose **Open next step** to finish the step,
if it is yours to finish. If the case must move regardless, a supervisor who may override the gate can allow it once,
with a reason, which covers open items and open steps together. Steps that only wait for a timer or a message do not
hold the case, and finishing the step lifts the hold at once. If Jube cannot reach the process engine it says so and the
case stays as it is until you try again.

{% comment %}SHOT id=process-gate-banner
     route=/cases
     steps=open-demo-case, open-decide-tile:Close
     frame=dialog
     state=the Close dialog of a case that has a process step still open, showing the banner that names the open step with its process and who holds it, and the Open next step action
     conveys=a case cannot be closed past an unfinished step, and the dialog says which step and what to do
     alt=The Close dialog of a case with an open process step, with a banner naming the step and its process and an Open next step action{% endcomment %}

![The Close dialog of a case with an open process step, with a banner naming the step and its process and an Open next step action](process-gate-banner.png)

### Seeing the decisions on a case

The **Decisions on this case** list, under Messages on the case page, shows every request made on the case, waiting or
settled: what was asked, its state (waiting for review, applied, rejected, expired, failed or withdrawn), who asked and
when, and the reason if one was given. Select **Show process** on a request to see who has reviewed it so far, and the
process diagram with the steps already taken outlined in green and the step it is at now outlined in blue. If the
engine cannot be reached the diagram is shown without progress and says so. You see the decisions of any case you can
see; you do not need any process permission.

### Seeing what a decision was based on

When a process decides something with a decision table, for example routing a case to a queue by its score, the
**Decision log** card on the case page shows each evaluation: the decision, its version, when it was evaluated, the
process instance it belonged to (select it to open the instance), and the rules that matched. Select **Show values** to
see the inputs the decision was given and the outputs it produced. The two lists above the rows narrow the log to one
decision or one step, and are drawn only where there is more than one to choose between. A decision that a process made
is shown inside the card of that process, under **Decisions this process made**, once the card is open, and the card on
the page itself lists only the decisions that have no card, such as those of a process that is no longer listed. If a
warning says the engine's copy is pending deletion, nothing is wrong with what you see: the log is complete, and the
engine is still to be told to forget its own copy. The same card appears on the page of a process instance. You see the
log of a case only when your roles can see the case.

## Reading a process diagram

Every process diagram in the product explains itself, on the *Tasks without a case* page, on the instance page and in
the definitions preview. On the case page the diagram is optional, behind **Show diagram** on an open process card, and
its explanation is the list of steps above it: click a step in the diagram to pin its details panel; the hover tooltip
and the **Explain a step** list are left out there.

- **Hover** over a step, or choose it from the **Explain a step** list under the diagram if you use the keyboard, and a
  one-line explanation appears: the step's name, what kind of step it is and, where the diagram belongs to a running
  process, where it stands.
- **Click** a step to pin a details panel under the diagram. It shows the step's name, what kind of step it is, **What
  to do** when the designer wrote an instruction, who is asked and when it is due, where the step stands, and **What
  happens next**. Escape or the close button dismisses it.

The colours on the diagram are the same everywhere: a green outline is a step that is done, a blue dashed outline is
where the process is now, and a thick red outline is a step that failed and raised an incident. A step with no colour
has not been reached yet. In the panel, a step that is waiting says who it waits for and since when, and carries a red
**Overdue** badge when its due time has passed.

The kinds of step, in plain words:

| On the diagram             | What it means                                                                                                                                                             |
|----------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A person step              | A person does it, usually the role named in the panel, and the process waits until they have.                                                                             |
| An automatic step          | Jube does it by itself, for example records an approval, adds a note to the case or sends an email. The panel shows how many attempts it took and how the last one ended. |
| A decision (diamond)       | The process goes one way or another depending on the conditions on the paths leaving it, for example whether a reviewer approved.                                         |
| A wait (clock or envelope) | The process pauses for a length of time, or until a reply message arrives, and then carries on.                                                                           |
| An end                     | The process stops here. The name of the end says how it ended, for example *Approved*.                                                                                    |

The **What to do** text is the instruction the process designer wrote on that step; if the panel has none, the designer
did not write one, and the step is described only by its kind and its name.

## Trying it with the demonstration data

The demonstration data is prepared so that you can see a review from start to finish with nothing to switch on. Sign in
as `Administrator`. `Reviewer` has a password that nobody knows, so first open Administration, then Platform, then
Security, then Users, choose `Reviewer` and choose Temporary password on the Sign-in tile; the one time password shown
is the one to sign in with, and `Reviewer` must change it when first signing in. Then open the Cases page and search by
case key for `PRC-CLOSE-1`, an open and unassigned case in the *Detailed Account Financial Transactions Cases* workflow
that carries no checklist items, so nothing stops it being closed. Under **Decide** choose **Close**, choose a reason
and press **Close case**. The close is not applied; a banner on the case says that the request is held for review. Sign
out and sign in as `Reviewer` with the one time password. Open the Cases page, find the review of `PRC-CLOSE-1` in
*Needs your action*, open the case and choose *Approve* under Decide, Next step. Open the case again and it is closed.
The cases `PRC-CLOSE-2` to `PRC-CLOSE-4` are there to repeat the exercise, for example to reject a request instead. The
closed cases `PRC-REOPEN-1` and `PRC-REOPEN-2` can be reopened through a review in the same way, but only after the
reopen binding of the workflow has been switched on, because it is installed switched off.
The [Scenarios](../Scenarios/index.md) section turns this and every other demonstration case into a worked walkthrough,
with a page for each, and switches the reopen binding on for you.

## Things that behave differently on purpose

- Claiming a task takes the case lock for you, and releasing the task gives it back. Completing a task takes the lock
  only for the moment of the completion and gives it back at once, so the next person in the process is never blocked by
  the one before. The exception is a case whose close is waiting for review: the person who asked keeps the lock, and
  the reviewers work from the task without taking it. Case locks otherwise work exactly as before.
- A process can change a case's status, assign it, close it, add a note or release a held payment, but only as the user
  its definition was approved to act as, and only what that user's permissions allow. Every such change shows in the
  case's own history like any other.
- You cannot see a process, an instance or a task whose definition requires permissions your role does not hold.
