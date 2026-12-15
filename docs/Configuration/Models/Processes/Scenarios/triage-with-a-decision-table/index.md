---
layout: default
title: Triage with a Decision Table
nav_order: 7
parent: Scenarios
grand_parent: Processes
---

# Triage with a decision table

## What this teaches

A decision table inside a process. *Triage a new case* looks up the review queue in the *Review routing* table, which
sends priority 4 and above to a senior review due in two hours and everything else to a standard review due in a day,
and creates the right task. You can read and edit the table without touching the diagram.

## The demonstration data

Case key: `PRC-TRIAGE-1`. `PRC-TRIAGE-1`, an open case in *Supervisor Review* with a *Triage a new case* instance
already running. The demonstration instance has priority 5, which is what the *Triage new cases* hook, installed
switched off, would pass when a case is created.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Administrator`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:triage-new-case -->

| Step           | Kind           | What happens                                                                                                                                                                    |
|----------------|----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Case created   | Start          | A case is created and a hook starts this process.                                                                                                                               |
| Find the queue | Decision table | Applies the decision table review_routing.                                                                                                                                      |
| Senior?        | Choice         | Decides from the review queue the routing table named. Senior goes to a senior review, anything else to a standard review. Arrows: Senior to Senior review; Standard to Review. |
| Senior review  | Person         | This is a senior case. Review it now, decide what happens next and record the decision in a case note, then press Done.                                                         |
| Review         | Person         | Review the case, decide what happens next and record the decision in a case note, then press Done.                                                                              |
| Reviewed       | End            | The senior review was done.                                                                                                                                                     |
| Reviewed       | End            | The standard review was done.                                                                                                                                                   |

<!-- /steps -->

The decision table *Review routing* (`review_routing`) is a decision table, not a diagram, and is read on the Process
definitions page.

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases** and search by case key for `PRC-TRIAGE-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Senior review*.
4. Write the decision in a case note, then press **Done**. The process ends as *Reviewed*.
5. Open **Administration**, then **Processes**, then **Process definitions**, and open *Review routing* to see the
   table. Change the threshold, submit and approve a new version to move the line between senior and standard.

{% comment %}SHOT id=scenario-triage-with-a-decision-table-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-triage-with-a-decision-table-needs-action.png)

What you will see: The case carries a *Senior review* task because the priority is 5. With a priority below 4 the same
process would have produced *Review*, due in a day.

## What to look at afterwards

- **Process instances**, process *Triage a new case*, the variable `queue` set by the table.
- **Case events** of the workflow: switch on *Triage new cases* to start the process for every new case.

{% comment %}SHOT id=scenario-triage-with-a-decision-table-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-triage-with-a-decision-table-instances.png)

## How to reset

Start *Triage a new case* by hand on another case; a manual start passes no priority, so give the table a rule for an
empty priority first or use the hook.
