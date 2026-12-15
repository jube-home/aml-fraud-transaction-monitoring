---
layout: default
title: Chargeback Handling
nav_order: 18
parent: Scenarios
grand_parent: Processes
---

# Chargeback handling

## What this teaches

A process that waits for an outside party and decides on what comes back. The analyst decides whether to dispute,
assembles evidence, and waits up to fourteen days for the scheme's response, which a case note records.

## The demonstration data

Case key: `PRC-CHARGEBACK-1`. `PRC-CHARGEBACK-1`, an open case in *Supervisor Review*. No instance is running: you start
it.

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

<!-- steps:chargeback-handling -->

| Step                         | Kind   | What happens                                                                                                                                                                                          |
|------------------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Chargeback received          | Start  | A person starts it by hand on a case about a chargeback. A case note wakes it through the Information received hook.                                                                                  |
| Read the case summary        | Jube   | Reads the summary of the case so the assessor starts from the original transaction. (jube.tool.CaseSummaryGet)                                                                                        |
| Assess the chargeback        | Person | Compare the chargeback reason with the original transaction and any delivery or authorisation evidence. Choose Dispute it if there is a defence, or Accept the chargeback, and say why for a dispute. |
| Dispute?                     | Choice | Decides from the assessment. A dispute goes to evidence gathering, anything else accepts the chargeback. Arrows: Dispute it to Assemble the evidence; Accept the chargeback to Chargeback accepted.   |
| Assemble the evidence        | Person | Gather proof of authorisation, delivery and customer contact, attach each to the case with a note, submit the dispute to the card scheme and press Done.                                              |
| Chargeback accepted          | End    | The chargeback was accepted without a dispute.                                                                                                                                                        |
| Response?                    | Choice | Waits for whichever happens first: a case note records the scheme's response, or fourteen days pass. Arrows: (unnamed) to Response received; (unnamed) to 14 days.                                    |
| Response received            | Wait   | The process carries on as soon as the response arrives.                                                                                                                                               |
| 14 days                      | Wait   | Waits fourteen days for the scheme to respond. If it has not by then the case is treated as lost.                                                                                                     |
| Decide the outcome           | Person | Read the scheme's response on the case. Choose Dispute won or Dispute lost, and say why.                                                                                                              |
| No response, treated as lost | End    | No response came in fourteen days, so the dispute is treated as lost.                                                                                                                                 |
| Won?                         | Choice | Decides from the outcome recorded. A lost dispute ends as lost, anything else ends as won. Arrows: Dispute lost to Dispute lost; Dispute won to Dispute won.                                          |
| Dispute lost                 | End    | The dispute was lost.                                                                                                                                                                                 |
| Dispute won                  | End    | The dispute was won.                                                                                                                                                                                  |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-CHARGEBACK-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Handle a chargeback* and press **Start**.
4. In the **Next steps** card of **Decide**, choose the tile *Next step: Assess the chargeback*.
5. Under **Outcome** choose *Dispute it*, write the **Reason (required)** and press **Done**.
6. In the **Next steps** card of **Decide**, choose the tile *Next step: Assemble the evidence*.
7. Press **Done**. The process waits at *Response?*.
8. Add a **Note** saying the scheme has answered.
9. Sign out and sign in as `Supervisor`. In the **Next steps** card of **Decide**, choose the tile *Next step: Decide
   the outcome*.
10. Choose *Dispute won* with a reason and press **Done**. The process ends as *Dispute won*.

{% comment %}SHOT id=scenario-chargeback-handling-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-chargeback-handling-needs-action.png)

What you will see: Accepting the chargeback ends the process at once as *Chargeback accepted*. Fourteen days with no
response ends as *No response, treated as lost*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Handle a chargeback* to see the instance,
  its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-chargeback-handling-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-chargeback-handling-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
