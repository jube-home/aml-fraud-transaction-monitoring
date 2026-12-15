---
layout: default
title: Alert Backlog Escalation
nav_order: 23
parent: Scenarios
grand_parent: Processes
---

# Alert backlog escalation

## What this teaches

An overdue task and an automatic escalation. An alert must be picked up within two minutes in this training copy (set
your own service level on a real process); if nobody picks it up within thirty minutes a timer sends it to a supervisor.

## The demonstration data

Case key: `PRC-BACKLOG-1`. `PRC-BACKLOG-1`, an open case in *Supervisor Review*, with an *Escalate an alert nobody has
picked up* instance running at *Pick up the alert*. Two minutes after it starts the task is overdue.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Analyst`
- `Supervisor`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:alert-backlog-escalation -->

| Step                           | Kind   | What happens                                                                                                                                                                                  |
|--------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Alert waiting                  | Start  | A person starts it by hand on a case, or a hook starts it from a case event.                                                                                                                  |
| Pick up the alert              | Person | Take the alert, read it and begin work on it, then press Done to say it has been picked up.                                                                                                   |
| Picked up                      | End    | An analyst picked the alert up.                                                                                                                                                               |
| PT30M                          | Wait   | Waits thirty minutes for someone to pick the alert up. If nobody has by then it goes to a supervisor.                                                                                         |
| Reassign or escalate the alert | Person | Nobody has picked this alert up. Give it to an analyst with capacity, or escalate it to the head of fraud, and say what you did.                                                              |
| Escalated?                     | Choice | Decides from the supervisor's choice. Escalation ends as escalated, anything else as reassigned. Arrows: Escalated to the head of fraud to Escalated; Reassigned to an analyst to Reassigned. |
| Escalated                      | End    | The alert was escalated to the head of fraud because nobody had picked it up.                                                                                                                 |
| Reassigned                     | End    | The alert was given to an analyst to work.                                                                                                                                                    |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases**. **Needs your action** lists *Pick up the alert* for `PRC-BACKLOG-1` with a red **Overdue** badge once
   two minutes have passed, and the bell shows a notice.
3. Do nothing for thirty minutes, or sign in as `Supervisor` after that time. **Needs your action** lists *Reassign or
   escalate the alert*.
4. In the **Next steps** card of **Decide**, choose the tile *Next step: Reassign or escalate the alert*.
5. Under **Outcome** choose *Escalated to the head of fraud*, write the **Reason (required)** and press **Done**. The
   process ends as *Escalated*. Had the analyst pressed **Done** on *Pick up the alert* it would have ended as *Picked
   up*.

{% comment %}SHOT id=scenario-alert-backlog-escalation-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-alert-backlog-escalation-needs-action.png)

What you will see: The overdue badge appears two minutes after the instance starts, which is why the supervisor's page
can show an overdue row from fresh.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Escalate an alert nobody has picked up* to
  see the instance, its diagram with the path taken, who completed each step and the variables.
- With **Overdue only** ticked the page lists the instance while it is late.

{% comment %}SHOT id=scenario-alert-backlog-escalation-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-alert-backlog-escalation-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
