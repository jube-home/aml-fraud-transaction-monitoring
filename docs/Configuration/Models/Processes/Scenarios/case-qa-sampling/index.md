---
layout: default
title: Case QA Sampling
nav_order: 22
parent: Scenarios
grand_parent: Processes
---

# Case QA sampling

## What this teaches

Quality assurance as a process. A supervisor scores a sampled case; a failure sends it back to the analyst and a pass
with coaching records what was said.

## The demonstration data

Case key: `PRC-QA-1`. `PRC-QA-1`, an open case in *Supervisor Review*, with a *Sample a case for quality* instance
running at *Score the case*, due in three working days.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Supervisor`
- `Analyst`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:case-qa-sampling -->

| Step                  | Kind   | What happens                                                                                                                                                                                                                                     |
|-----------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Case sampled          | Start  | A person starts it by hand on a case chosen for quality sampling.                                                                                                                                                                                |
| Read the case summary | Jube   | Reads the summary of the case so the scorer sees what was decided and why. (jube.tool.CaseSummaryGet)                                                                                                                                            |
| Score the case        | Person | Read the notes, the evidence and the decision. Choose Meets the standard, Pass with coaching, or Fails the standard, and say what was wrong for the last two.                                                                                    |
| Score?                | Choice | Decides from the score. A failure goes back for correction, coaching is recorded, and anything else passes. Arrows: Fails the standard to Correct the case; Pass with coaching to Record the coaching; Meets the standard to Meets the standard. |
| Correct the case      | Person | The case failed the standard. Correct what the scorer found wrong, record it in a case note and press Done.                                                                                                                                      |
| Record the coaching   | Person | Talk the analyst through what could be better, record what you said in a case note and press Done.                                                                                                                                               |
| Meets the standard    | End    | The case meets the quality standard.                                                                                                                                                                                                             |
| Corrected             | End    | The case was corrected.                                                                                                                                                                                                                          |
| Passed with coaching  | End    | The case passed and coaching was recorded for the analyst.                                                                                                                                                                                       |

<!-- /steps -->

## Walkthrough

1. Sign in as `Supervisor`.
2. Open **Cases** and search by case key for `PRC-QA-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Score the case*.
4. Under **Outcome** choose *Fails the standard*, write the **Reason (required)** and press **Done**.
5. Sign out and sign in as `Analyst`. In the **Next steps** card of **Decide**, choose the tile *Next step: Correct the
   case*.
6. Press **Done**. The process ends as *Corrected*.

{% comment %}SHOT id=scenario-case-qa-sampling-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-case-qa-sampling-needs-action.png)

What you will see: *Pass with coaching* goes to *Record the coaching* and ends as *Passed with coaching*; *Meets the
standard* ends as *Meets the standard*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Sample a case for quality* to see the
  instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-case-qa-sampling-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-case-qa-sampling-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
