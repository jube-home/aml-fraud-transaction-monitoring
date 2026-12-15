---
layout: default
title: The Supervisor's View of Every Process
nav_order: 10
parent: Scenarios
grand_parent: Processes
---

# The supervisor's view of every process

## What this teaches

How a supervisor sees all the work in flight. The Process instances page filters by state, process, step, who is being
waited on, case key, who started it and when, and shows whether anything is overdue or has an incident. This page
teaches the filters on data that has something for each of them.

## The demonstration data

Case key: `PRC-BACKLOG-1`. Running instances of the other scenarios on this site, one *Escalate an alert nobody has
picked up* instance that goes overdue two minutes after it starts (`PRC-BACKLOG-1`), and one *Take an evidence snapshot*
instance that has already finished (`PRC-SNAPSHOT-1`). A failed step, which would show an incident and teach **Retry**,
is not in the demonstration data: an incident is the engine's record of a step that failed after its retries, and the
only ways to make one are to break a tool or to fake the engine's state, neither of which is honest teaching data.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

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

<!-- steps:case-evidence-snapshot -->

| Step                   | Kind  | What happens                                                                                              |
|------------------------|-------|-----------------------------------------------------------------------------------------------------------|
| Snapshot requested     | Start | A person starts it by hand on a case, or a hook starts it from a case event.                              |
| Read the case summary  | Jube  | Reads the summary of the case so the snapshot records its state. (jube.tool.CaseSummaryGet)               |
| Look for similar cases | Jube  | Finds cases that look like this one so the snapshot records what was alike. (jube.tool.CaseSimilarityGet) |
| Snapshot taken         | End   | The evidence snapshot was taken in full.                                                                  |

<!-- /steps -->

## Walkthrough

1. Sign in as `Supervisor`.
2. Open **Administration**, then **Processes**, then **Process instances**.
3. Under **State** choose **Running** and press **Search**: every instance still in flight.
4. Tick **Overdue only** and press **Search**: the *Pick up the alert* instance, once its two minutes have passed.
5. Clear it with **Clear filters**, choose **Completed** and press **Search**: the finished snapshot with its outcome.
6. Choose a case key, or a role under **Waiting on**, to find the work waiting for a role or a person.
7. Tick **With an incident only**. With nothing failed the answer is none, which is what a healthy platform looks like.

{% comment %}SHOT id=scenario-supervisor-view-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-supervisor-view-needs-action.png)

What you will see: Each row shows the process, case, state, step, who it waits on, age, due time, who started it and the
outcome. Overdue and incident are marked on the row.

## What to look at afterwards

- Open a row for the diagram, the timeline, the steps Jube ran and the variables.
- On an instance with an open incident the page offers **Retry**, which is how a failed step is run again.

{% comment %}SHOT id=scenario-supervisor-view-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-supervisor-view-instances.png)

## How to reset

The overdue instance stays overdue until someone picks the alert up or it escalates; completed instances stay completed.
