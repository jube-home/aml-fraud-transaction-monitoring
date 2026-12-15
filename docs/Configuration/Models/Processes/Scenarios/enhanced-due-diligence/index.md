---
layout: default
title: Enhanced Due Diligence
nav_order: 13
parent: Scenarios
grand_parent: Processes
---

# Enhanced due diligence

## What this teaches

Three people and a possible exit. Evidence is collected, a supervisor assesses the risk, and only an exit needs the
sign-off of a different person. Due times are in working hours.

## The demonstration data

Case key: `PRC-EDD-1`. `PRC-EDD-1`, an open case in *Supervisor Review*. No instance is running: you start it.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Analyst`
- `Supervisor`
- `Administrator`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:enhanced-due-diligence -->

| Step                                  | Kind   | What happens                                                                                                                                                                                                                                                                                      |
|---------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Enhanced due diligence triggered      | Start  | A person starts it by hand on a case about a high risk customer.                                                                                                                                                                                                                                  |
| Read the case summary                 | Jube   | Reads the summary of the case so the review starts from what Jube already knows. (jube.tool.CaseSummaryGet)                                                                                                                                                                                       |
| Collect the extra evidence            | Person | Gather source of wealth, beneficial ownership and the purpose of the relationship, and attach each document to the case with a note, then press Done.                                                                                                                                             |
| Assess the customer risk              | Person | Read the evidence. Choose Keep the relationship if the risk is acceptable, Keep with restrictions if it needs controls, or Exit the relationship, and say why for the last two.                                                                                                                   |
| Outcome?                              | Choice | Decides from the assessment. An exit needs senior sign-off, restrictions end as restricted, and anything else keeps the relationship. Arrows: Exit the relationship to Senior sign-off of the exit; Keep with restrictions to Kept with restrictions; Keep the relationship to Relationship kept. |
| Senior sign-off of the exit           | Person | The assessor wants to exit the relationship. Agree only if the evidence supports it, and say why. You must be a different person from the assessor.                                                                                                                                               |
| Kept with restrictions                | End    | The relationship continues, with restrictions on the account.                                                                                                                                                                                                                                     |
| Relationship kept                     | End    | The review concluded that the relationship stays as it is.                                                                                                                                                                                                                                        |
| Agreed?                               | Choice | Decides whether senior management agreed to the exit. If not, the relationship is kept with restrictions. Arrows: Do not exit to Exit declined, kept with restrictions; Agree to exit to Exit agreed.                                                                                             |
| Exit declined, kept with restrictions | End    | A supervisor did not agree to exit, so the relationship continues with restrictions.                                                                                                                                                                                                              |
| Exit agreed                           | End    | A supervisor agreed that the relationship should end.                                                                                                                                                                                                                                             |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-EDD-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Enhanced due diligence* and press **Start**.
4. In the **Next steps** card of **Decide**, choose the tile *Next step: Collect the extra evidence*.
5. Press **Done**.
6. Sign out and sign in as `Supervisor`. In the **Next steps** card of **Decide**, choose the tile *Next step: Assess
   the customer risk*.
7. Under **Outcome** choose *Exit the relationship*, write the **Reason (required)** and press **Done**.
8. Sign out and sign in as `Administrator`. In the **Next steps** card of **Decide**, choose the tile *Next step: Senior
   sign-off of the exit*.
9. Choose *Agree to exit* with a reason and press **Done**. The process ends as *Exit agreed*; *Do not exit* ends it as
   *Exit declined, kept with restrictions*.

{% comment %}SHOT id=scenario-enhanced-due-diligence-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-enhanced-due-diligence-needs-action.png)

What you will see: The first step the tool *Read the case summary* runs by itself. Keeping the relationship or keeping
it with restrictions ends without a sign-off.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Enhanced due diligence* to see the instance,
  its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-enhanced-due-diligence-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-enhanced-due-diligence-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
