---
layout: default
title: Form Collects Then Routes
nav_order: 25
parent: Scenarios
grand_parent: Processes
---

# Form collects then routes

## What this teaches

A case form inside a process. The task opens a case form, the answers become process variables through the task's
declared field mapping, and a gateway routes on them: urgent goes to a supervisor within an hour, anything else to an
analyst within a day.

## The demonstration data

Case key: `PRC-INTAKE-1`. `PRC-INTAKE-1`, an open case in *Supervisor Review*, and the case form *Alert intake form* in
the workflow (visible to the four demonstration users' roles). No instance is running: you start it.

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

<!-- steps:intake-form-routing -->

| Step                     | Kind   | What happens                                                                                                                                                                   |
|--------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Intake needed            | Start  | A person starts it by hand on a case.                                                                                                                                          |
| Complete the intake form | Person | Open the form, record whether you reached the customer and how urgent the case is, summarise what you learned, and submit it.                                                  |
| Urgent?                  | Choice | Decides from the urgency recorded on the form. Urgent goes to an urgent review, anything else to a routine review. Arrows: Urgent to Urgent review; Routine to Routine review. |
| Urgent review            | Person | The intake form says this case is urgent. Review it now, decide what happens next and record the decision in a case note, then press Done.                                     |
| Routine review           | Person | Review the case, decide what happens next and record the decision in a case note, then press Done.                                                                             |
| Urgent review done       | End    | The urgent review was done.                                                                                                                                                    |
| Routine review done      | End    | The routine review was done.                                                                                                                                                   |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-INTAKE-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Intake form then route* and press **Start**.
4. In the **Next steps** card of **Decide**, choose the tile *Next step: Complete the intake form*.
5. The form opens in a window. Answer *Was the customer reached?* and *How urgent is it?*, write a summary and press
   **Submit and complete**.
6. If you chose Urgent, sign out and sign in as `Supervisor`: **Needs your action** lists *Urgent review*. If you chose
   Routine, *Routine review* is for the analyst role.
7. Choose the case key, then under **Decide** choose **Next step** and press **Done** on the review. The process ends as
   *Urgent review done* or *Routine review done*.

{% comment %}SHOT id=scenario-intake-form-routing-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-intake-form-routing-needs-action.png)

What you will see: The form is recorded against the case in the usual way, and the variables `contacted` and `urgency`
appear on the instance.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Intake form then route* to see the instance,
  its diagram with the path taken, who completed each step and the variables.
- Open the form in the workflow to see the template that the task draws.

{% comment %}SHOT id=scenario-intake-form-routing-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-intake-form-routing-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
