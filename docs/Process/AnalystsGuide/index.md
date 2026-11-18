---
layout: default
title: Analyst's Guide
nav_order: 1
parent: Processes
---

# Analyst's Guide

When a process needs a person, it creates a **task** and waits. This guide shows how you find your tasks, how to
complete one, and how to see where a case stands in a process.

You need nothing new to work cases. If your administrators have not switched processes on, you will see none of this.

## Where your tasks are

**My tasks** is a menu item of its own, beside Cases. It appears if your role holds the *Complete Process Tasks*
permission. It lists every task waiting for your role and refreshes by itself.

{% comment %}SHOT id=process-my-tasks
     route=/tasks
     steps=none
     frame=page
     state=the My tasks page listing the tasks waiting for the signed-in role with the task, process, case, who holds it, when it was created and its due time, an overdue task carrying a red Overdue badge, and an empty list when nothing is waiting
     conveys=every task waiting for the role is in one list that shows who holds it and which are overdue
     alt=The My tasks page listing waiting tasks with their process, case, holder, created time and due time, an overdue task marked with a red badge{% endcomment %}

![The My tasks page listing waiting tasks with their process, case, holder, created time and due time, an overdue task marked with a red badge](process-my-tasks.png)

When a task appears for your role the bell shows a notice, "A process task is waiting for you: <task>", and selecting it
takes you to My tasks. Everyone in the role is told once. When someone claims the task the notice disappears for everyone
else, and when the task is completed it disappears for the claimer too, so the bell only ever lists work that is still
open. A role is told only about tasks of processes its members are allowed to start.

**Due and overdue.** A task whose process sets a due time shows it in the Due column. Once the time has passed the column
reads **Overdue** in red, and everyone in the role gets one bell notice, "A process task is overdue: <task>", which takes you
to My tasks. The notice goes when the task is completed.

**Approvals of changes.** A task that asks you to approve a change to a model (a field, a list or other setup) shows
what is being approved in place of a case number, for example "Request XPath: amount version 1". Approve or Reject, with
an optional reason, records your approval or rejection through the normal approval rules: you cannot approve a change you
made yourself, and you need the approval permission.

## Completing a task

1. Open **My tasks** and select a task. The page shows the diagram with the step the process is waiting at
   highlighted, so you can see what the task is part of.
2. The task's form opens in the panel. It is the same case form you would open from the case page: the same fields,
   the same validation messages and the same rules about what you may enter.
3. Submit it. The form is recorded against the case in the usual way, and the process continues from where it
   waited.

A submission is safe to repeat. If your connection drops between pressing Submit and seeing the result, submit again:
the form is recorded once and the process advances once.

If the task's form is not one your role can submit, or the case has been moved out of your role's reach, the page says
so and nothing is recorded.

## Claiming a task

A task that is about a case can be claimed. Claiming does two things at once: the task is held by you, and the **case is
locked to you**, exactly as if you had taken the case from the case page. Nobody else can complete the task or work the
case while you hold it. The My tasks list shows who holds each task (or "Unclaimed").

- **Claim** on the task panel takes the task and the case. If someone else already holds the task, or the case is locked
  to someone else, you are told so and nothing changes.
- **Completing an unclaimed task claims it for you first.** You never need to claim as a separate step; claim
  explicitly when you want to hold a task before you start on it.
- **Release** gives the task back to the role and unlocks the case. Only the person who claimed a task can release it,
  or an administrator of process incidents, who frees the task even when the case lock belongs to someone else (a
  supervisor then breaks that lock from the case page in the usual way).
- A task held by someone else cannot be completed by you; the buttons are disabled and the panel names who holds it.
- A task with no case, such as an acknowledgement, can still be claimed; there is simply no case to lock.
- **Reassign.** Someone who holds the administer-incidents permission sees **Reassign** on the task panel: name the person,
  give a reason (required) and the task, and its case lock, moves to them. A task that is not about a case is reassigned
  the same way. The reason is kept with the claim.
- If your administrators set an idle limit, a claim that nobody has touched for that long is released by itself and the case
  lock is given back.

## Seeing where a case stands

On the case page, the **Processes** strip lists the process instances for this case, each with its state. When a task is
waiting for you on this case it says **Next step: <task>** with a **Do it now** button that opens My tasks, a red Overdue
badge when it is late, and who holds it if someone else does. When a process is running and nothing is waiting for you it
says that it is waiting on someone else.

{% comment %}SHOT id=process-case-strip
     route=/cases
     steps=open-demo-case
     frame=page
     state=the case page of the demonstration case showing the Processes strip with the running process instance, its state badge and, when a task is waiting for the signed-in person, the Next step line with the Do it now button
     conveys=the case page names the next step for you, whether it is overdue and who holds it, without opening any other screen
     alt=The case page with the Processes strip listing a running process and a Next step line with a Do it now button{% endcomment %}

![The case page with the Processes strip listing a running process and a Next step line with a Do it now button](process-case-strip.png)

**Starting a process by hand.** With the permission to start processes, the same card has a **Start a process on this case** list of the approved processes and a **Start** button. Choose one, for example *Request information*, and press Start: the process starts with this case as what it is about, so its tasks and diagram appear on this card straight away. The processes that start by themselves, from a hook or from using a form, macro, status or action that has a process attached, are set up by a designer and need nothing from you.

The cases list carries the same information: with the permission to see processes there is a **Process** column with a
**Process running** or **Waiting on me** chip, and a **Process** filter above the list to show only the cases where a
process is running or where something is waiting for you. The filter applies to the cases already loaded on the page.

Select an instance to see its diagram: Select an instance to see its diagram:

| Marker on the diagram | Meaning                                        |
|-----------------------|------------------------------------------------|
| Green outline         | A step that has completed                      |
| Blue dashed outline   | The step the instance is at now                |
| Thick red outline     | A step that failed (an incident)               |

The instance page also shows the steps in order with their outcome, so a supervisor can answer "why has this case
not moved?" without asking anyone to look at the engine.

## When an action needs review

Some actions can be sent to a review process: closing a case, moving it into a particular status, reopening it, releasing
or refusing a held payment, submitting a particular form or running a particular macro. You do the action in the same
dialog and the same checks run, but the case does not change: it shows **Closing this case is waiting for review** (or
whichever action it was), with who asked and when, and nothing has changed yet. The reviewers pick the work up in My
tasks. When they approve, the action is carried out with the history entries it would have had if you had done it
yourself. If they reject, nothing changes and the reason is recorded on the request. You can **withdraw** your own request
while it is waiting, for example if you chose the wrong case.

You keep the case while it waits. You can still do other things to it, but not ask for the same kind of action again;
asking shows the request already waiting. If the review process cannot be reached you are told so and nothing is changed;
try again later or ask an administrator.

A form you complete as a task of a process is never sent for review a second time: it is part of that process already.

A note filed under an action that needs review is held in the same way. Its attachments are not sent with it, because the note does not exist yet: you are told how many were left out, and can attach them once the note has been added.

### Reviewing a request

{% comment %}SHOT id=process-decision-banner
     route=/cases
     steps=open-demo-case
     frame=page
     state=the case page of a case with a pending close request showing the decision banner that names the action, who asked, when and which process is deciding it
     conveys=a case with an action waiting for review says so on the page and names the process that is deciding it
     alt=The case page with a banner saying a close request is waiting for review by a named process{% endcomment %}

![The case page with a banner saying a close request is waiting for review by a named process](process-decision-banner.png)


If you are a reviewer, the request appears in **My tasks** as **Decision on case N: closing this case** (or whichever
action). Open the task, claim it if you like, type a reason if you will reject, and choose **Approve** or **Reject**. You
cannot approve your own request: the process only applies it once someone else has approved. A rejection reason is shown
to the person who asked.

### When a request is rejected, expires or fails

You are told in the bell when a request you made ends without the action being made: **rejected** (with the reviewers'
reason), **expired** (nobody decided in time), **failed** (the case changed while it waited, or the action was refused when it
was applied) or **withdrawn** by someone else. The notice opens the case. Nothing was changed, so you can ask again.

### When a process is holding the case

Some processes hold a case until they finish. If you try to close the case, or move it out of a status, and a process it
started is still running, you are told which one and nothing changes. Let it finish; the hold lifts as soon as it does. If
it is stuck, ask an administrator of process incidents to cancel it.

### Seeing the decisions on a case

The **Decisions on this case** list, under Messages on the case page, shows every request made on the case, waiting or
settled: what was asked, its state (waiting for review, applied, rejected, expired, failed or withdrawn), who asked and
when, and the reason if one was given. Select **Show process** on a request to see who has reviewed it so far, and the
process diagram with the steps already taken outlined in green and the step it is at now outlined in blue. If the
engine cannot be reached the diagram is shown without progress and says so. You see the decisions of any case you can
see; you do not need any process permission.

## Trying it with the demonstration data

The demonstration data is prepared so that you can see a review from start to finish with nothing to switch on. Sign in as `Administrator`, open the Cases page and search by case key for `PRC-CLOSE-1`, an open and unassigned case in the *Detailed Account Financial Transactions Cases* workflow that carries no checklist items, so nothing stops it being closed. Move the case to a closed status such as *Reported*. The close is not applied; a banner on the case says that the request is held for review. Sign out and sign in as `Reviewer`, whose password is `Reviewer` and which you must change when you first sign in. Open *My process tasks*, open the review task for `PRC-CLOSE-1` and choose *Approve*. Open the case again and it is closed. The cases `PRC-CLOSE-2` to `PRC-CLOSE-4` are there to repeat the exercise, for example to reject a request instead. The closed cases `PRC-REOPEN-1` and `PRC-REOPEN-2` can be reopened through a review in the same way, but only after the reopen binding of the workflow has been switched on, because it is installed switched off.

## Things that behave differently on purpose

- Claiming or completing a task takes the case lock for you, and releasing the task gives it back. The exception is a case whose close is waiting for review: the person who asked keeps the lock, and the reviewers work from the task without taking it. Case locks otherwise work exactly as before.
- A process can change a case's status, assign it, close it, add a note or release a held payment, but only as the user its definition was approved to act as, and only what that user's permissions allow. Every such change shows in the case's own history like any other.
- You cannot see a process, an instance or a task whose definition requires permissions your role does not hold.
