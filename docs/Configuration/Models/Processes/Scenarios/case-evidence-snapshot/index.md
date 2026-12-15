---
layout: default
title: Automatic Evidence Snapshot
nav_order: 26
parent: Scenarios
grand_parent: Processes
---

# Automatic evidence snapshot

## What this teaches

A process with no person in it. It reads the case summary and looks for similar cases through two Jube tools and ends by
itself, so a case can carry a record of what Jube knew when it ran. It shows what *Steps run by Jube* look like and how
an automatic process ends.

## The demonstration data

Case key: `PRC-SNAPSHOT-1`. `PRC-SNAPSHOT-1`, an open case in *Supervisor Review*, with a *Take an evidence snapshot*
instance that has already run to completion.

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

<!-- steps:case-evidence-snapshot -->

| Step                   | Kind  | What happens                                                                                              |
|------------------------|-------|-----------------------------------------------------------------------------------------------------------|
| Snapshot requested     | Start | A person starts it by hand on a case, or a hook starts it from a case event.                              |
| Read the case summary  | Jube  | Reads the summary of the case so the snapshot records its state. (jube.tool.CaseSummaryGet)               |
| Look for similar cases | Jube  | Finds cases that look like this one so the snapshot records what was alike. (jube.tool.CaseSimilarityGet) |
| Snapshot taken         | End   | The evidence snapshot was taken in full.                                                                  |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Administration**, then **Processes**, then **Process instances**.
3. Choose **Completed**, search for `PRC-SNAPSHOT-1` and open the row.
4. Read the diagram: every step is marked as done. Under **Steps run by Jube** are *Read the case summary* and *Look for
   similar cases*, with topics `jube.tool.CaseSummaryGet` and `jube.tool.CaseSimilarityGet`.
5. Start another one: open the case, choose **Start a process** under **Decide**, choose *Take an evidence snapshot* and
   press **Start**. It finishes within seconds.

{% comment %}SHOT id=scenario-case-evidence-snapshot-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-case-evidence-snapshot-needs-action.png)

What you will see: The instance has the outcome *Snapshot taken*. If either tool fails, the error path ends it as
*Partial snapshot* or *Snapshot could not be taken*.

## What to look at afterwards

- **Variables** lists each step's result under its step id, for example `summary_result`.
- **Process instances**: search for the case key and filter on the process *Take an evidence snapshot* to see the
  instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-case-evidence-snapshot-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-case-evidence-snapshot-instances.png)

## How to reset

Start it again by hand as often as you like; each start is a new instance.
