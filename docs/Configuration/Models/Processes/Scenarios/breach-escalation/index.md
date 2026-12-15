---
layout: default
title: Breach Escalation
nav_order: 4
parent: Scenarios
grand_parent: Processes
---

# Breach escalation

## What this teaches

A task with a due time counted in working hours. When a case checklist item misses its service level, *Escalate on
breach* creates a task for the Administrator or Process Reviewer role due in four working hours, with an overdue badge
and a bell notice once the time passes, and a choice between resolving the breach and escalating it with a reason.

## The demonstration data

Case key: `PRC-CLOSE-4`. `PRC-CLOSE-4`, an open case in *Restricted*, with an *Escalate on breach* instance already
running at *Review the breach*. The hook *Escalate on checklist breach* is installed switched off, so only this instance
exists; the real start is a checklist item breaching its service level once the hook is switched on in the **Case
events** card of the workflow.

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

<!-- steps:escalate-on-breach -->

| Step                 | Kind   | What happens                                                                                                                                                            |
|----------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Service level missed | Start  | A case checklist item breaches its service level and a hook starts this process.                                                                                        |
| Review the breach    | Person | A case checklist item has missed its service level. Find out why, then choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over. |
| Escalate?            | Choice | Decides whether the reviewer chose to escalate. Escalate goes to a supervisor, anything else ends as reviewed. Arrows: Resolved to Reviewed; Escalate to Escalated.     |
| Reviewed             | End    | The reviewer found the breach resolved, so nothing more is needed.                                                                                                      |
| Escalated            | End    | The reviewer escalated the breach.                                                                                                                                      |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases**. **Needs your action** lists *Review the breach* for `PRC-CLOSE-4` with its due time.
3. Choose the case key, then in the **Next steps** card of **Decide** choose the tile *Next step: Review the breach*.
4. Choose **Outcome**, then *Escalate to a supervisor*. The box now says **Reason (required)**; write the reason and
   press **Done**.
5. The process ends as *Escalated*. Had you chosen *Breach resolved* it would have ended as *Reviewed* with no reason
   needed.

{% comment %}SHOT id=scenario-breach-escalation-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-breach-escalation-needs-action.png)

What you will see: The panel shows the due time counted in working hours through the tenant's working calendar. After
the due time the row carries a red **Overdue** badge and the role gets a bell notice. The *Alert backlog escalation*
scenario has an instance that goes overdue within minutes of it starting.

## What to look at afterwards

- **Process instances**, process *Escalate on breach*: the *Escalated* outcome, the reason in the variables, and with
  **Overdue only** the instance while it was late.
- The **Case events** card of the workflow lists the disabled case event that would start this process from a real
  breach.

{% comment %}SHOT id=scenario-breach-escalation-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-breach-escalation-instances.png)

## How to reset

Start *Escalate on breach* by hand again from **Decide** on `PRC-CLOSE-4` once the first instance has finished.
