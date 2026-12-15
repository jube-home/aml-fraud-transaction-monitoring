---
layout: default
title: Suspicious Activity Report Filing
nav_order: 16
parent: Scenarios
grand_parent: Processes
---

# Suspicious activity report filing

## What this teaches

A loop and a deadline. A report can be sent back for rework as many times as needed, and a timer on the filing step
escalates a report that has not been recorded as filed within two days.

## The demonstration data

Case key: `PRC-SAR-1`. `PRC-SAR-1`, an open case in *Supervisor Review*, with a *File a suspicious activity report*
instance running at *Draft the report*.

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

<!-- steps:suspicious-activity-report-filing -->

| Step                               | Kind   | What happens                                                                                                                                                                                                                                                                                       |
|------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Suspicion confirmed                | Start  | A person starts it by hand on a case where suspicion has been confirmed.                                                                                                                                                                                                                           |
| Draft the report                   | Person | Write the narrative, name the parties and list the transactions on the case, attach the draft with a case note, then press Done.                                                                                                                                                                   |
| Approve the report for filing      | Person | Read the draft. Choose Approve for filing, Send back for rework or Decide not to file, and say why for the last two. You must be a different person from the author.                                                                                                                               |
| Decision?                          | Choice | Decides from the approver's choice. Rework returns to the draft, a decision not to file ends the process, and anything else goes to filing. Arrows: Send back for rework to Draft the report; Decide not to file to Decided not to file; Approve for filing to File the report with the authority. |
| Decided not to file                | End    | The decision was not to file, and the reason stays on the case.                                                                                                                                                                                                                                    |
| File the report with the authority | Person | Submit the approved report to the financial intelligence unit, then record the reference number in a case note and press Done.                                                                                                                                                                     |
| Report filed                       | End    | The report was filed with the authority.                                                                                                                                                                                                                                                           |
| P2D                                | Wait   | Waits two days for the filing to be recorded. If it has not been by then the filing is escalated.                                                                                                                                                                                                  |
| Escalated, filing at risk          | End    | Filing was late, so it was escalated.                                                                                                                                                                                                                                                              |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-SAR-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Draft the report*.
4. Press **Done**.
5. Sign out and sign in as `Supervisor`. In the **Next steps** card of **Decide**, choose the tile *Next step: Approve
   the report for filing*.
6. Under **Outcome** choose *Send back for rework*, write the **Reason (required)** and press **Done**. The draft
   returns to the analyst.
7. As `Analyst` complete *Draft the report* again, then as `Supervisor` choose the **Next step** tile, choose *Approve
   for filing* under **Outcome** and press **Done**. The supervisor who sent the draft back can review it again, because
   the rule that a reviewer must be a different person only excludes people who completed other steps.
8. In the **Next steps** card of **Decide**, choose the tile *Next step: File the report with the authority*.
9. Record the reference in a note and press **Done**. The process ends as *Report filed*.

{% comment %}SHOT id=scenario-suspicious-activity-report-filing-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-suspicious-activity-report-filing-needs-action.png)

What you will see: Rework returns to the draft; *Decide not to file* ends as *Decided not to file*; if filing is not
recorded within two days the process ends as *Escalated, filing at risk*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *File a suspicious activity report* to see
  the instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-suspicious-activity-report-filing-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-suspicious-activity-report-filing-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
