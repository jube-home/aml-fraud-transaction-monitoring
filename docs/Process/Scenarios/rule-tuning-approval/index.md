---
layout: default
title: Rule tuning approval
nav_order: 21
parent: Scenarios
grand_parent: Processes
---

# Rule tuning approval

## What this teaches

Evidence, then a decision with three answers. The supervisor can approve, reject, or approve a trial in shadow, and a trial is a separate task that records what was seen.

## What is seeded

Seeded key: `PRC-TUNING-1`. `PRC-TUNING-1`, an open case in *Supervisor Review* standing for a proposed change to a rule threshold. No instance is running: you start it.

The demonstration seed adds all of this to every tenant that has the demonstration model, whether the database is new or already in use, and it adds it only once: editing or deleting a seeded item is never undone. Seeded processes are installed approved and run as the Administrator account, so their automatic steps work out of the box when the process engine is on, which it is in the Docker quickstart. The same first run gives the *Process Supervisor* and *Process Analyst* roles, which the `Supervisor` and `Analyst` users hold, the same access to the workflow, its statuses, actions, forms, macros, displays, filters and fields as the Administrator role has, so that every walkthrough can be followed by the person it names.

## Who signs in

- `Analyst`
- `Supervisor`

The seeded `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it must be changed at the first sign-in (see the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that runs.

<!-- steps:rule-tuning-approval -->
| Step | Kind | What happens |
|------|------|--------------|
| Tuning proposed | Start | A person starts it by hand on a case that records a proposed rule change. |
| Read the case summary | Jube | Reads the summary of the case so the evidence is recorded against what the proposal says. (jube.tool.CaseSummaryGet) |
| Record the backtest evidence | Person | Run a backtest of the proposed threshold on the model, then record the alerts it would have added and removed, and the fraud it would have caught or missed, in a case note. Press Done. |
| Decide on the tuning | Person | Read the evidence. Choose Approve the tuning, Approve a trial in shadow, or Reject the tuning, and say why for the last two. You must be a different person from the proposer. |
| Decision? | Choice | Decides from the supervisor's choice. A trial goes to a shadow trial, a rejection ends the process, and anything else is made. Arrows: Approve a trial in shadow to Run the trial in shadow; Reject the tuning to Tuning rejected; Approve the tuning to Make the change. |
| Run the trial in shadow | Person | Put the proposed rule in shadow beside the live one, watch it for a week and record what you saw in a case note. Press Done. |
| Tuning rejected | End | The tuning was rejected and nothing changed. |
| Make the change | Person | Make the approved change to the rule under the ordinary approval rules, note the version in a case note and press Done. |
| Trial run in shadow | End | The tuning is running in shadow so its effect can be seen before it goes live. |
| Tuning made | End | The tuning was approved and made. |
<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-TUNING-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Approve a rule tuning* and press **Start**.
4. Under **Decide** choose **Next step**. The tile reads *Next step: Record the backtest evidence*.
5. Write the evidence in a case note and press **Done**.
6. Sign out and sign in as `Supervisor`. Under **Decide** choose **Next step**. The tile reads *Next step: Decide on the tuning*.
7. Under **Outcome** choose *Approve a trial in shadow*, write the **Reason (required)** and press **Done**.
8. Sign out and sign in as `Analyst`, choose **Next step** (*Run the trial in shadow*) and press **Done**. The process ends as *Trial run in shadow*.

{% comment %}SHOT id=scenario-rule-tuning-approval-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-rule-tuning-approval-needs-action.png)

What you will see: Approving ends via *Make the change* as *Tuning made*; rejecting ends as *Tuning rejected*. The change itself is made under the ordinary approval rules.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Approve a rule tuning* to see the instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-rule-tuning-approval-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-rule-tuning-approval-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has finished, or recreate the database volumes of the stack to return the seeded case and instance to their first state.
