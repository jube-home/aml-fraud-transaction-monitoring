---
layout: default
title: Dormant Account Reactivation
nav_order: 19
parent: Scenarios
grand_parent: Processes
---

# Dormant account reactivation

## What this teaches

Verification before approval, and a different approver. A failed verification ends the process at once without troubling
the supervisor.

## The demonstration data

Case key: `PRC-DORMANT-1`. `PRC-DORMANT-1`, an open case in *Supervisor Review*. No instance is running: you start it.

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

<!-- steps:dormant-account-reactivation -->

| Step                                | Kind   | What happens                                                                                                                                                                                                                            |
|-------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Dormant account active              | Start  | A person starts it by hand on a case raised by activity on a dormant account.                                                                                                                                                           |
| Read the case checklist             | Jube   | Reads the checklist of the case so the verifier sees which checks are already done. (jube.tool.CaseChecklistGet)                                                                                                                        |
| Verify the customer's identity      | Person | Contact the customer and verify their identity against the file. Choose Identity verified, or Could not verify and say why.                                                                                                             |
| Verified?                           | Choice | Decides from the verification. If identity could not be verified the account stays dormant, anything else goes to approval. Arrows: Could not verify to Identity not verified, kept dormant; Identity verified to Approve reactivation. |
| Identity not verified, kept dormant | End    | The customer could not be verified, so the account stays dormant.                                                                                                                                                                       |
| Approve reactivation                | Person | Read the verification and the activity that triggered this. Choose Reactivate or Keep dormant, and say why for the second. You must be a different person from the verifier.                                                            |
| Reactivate?                         | Choice | Decides whether the supervisor approved. If not, the account stays dormant. Arrows: Keep dormant to Kept dormant; Reactivate the account to Account reactivated.                                                                        |
| Kept dormant                        | End    | The account stays dormant.                                                                                                                                                                                                              |
| Account reactivated                 | End    | The account was reactivated.                                                                                                                                                                                                            |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-DORMANT-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Reactivate a dormant account* and press **Start**.
4. In the **Next steps** card of **Decide**, choose the tile *Next step: Verify the customer's identity*.
5. Under **Outcome** choose *Identity verified* and press **Done**.
6. Sign out and sign in as `Supervisor`. In the **Next steps** card of **Decide**, choose the tile *Next step: Approve
   reactivation*.
7. Choose *Reactivate the account* and press **Done**. The process ends as *Account reactivated*. *Keep dormant* needs a
   **Reason (required)**.

{% comment %}SHOT id=scenario-dormant-account-reactivation-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-dormant-account-reactivation-needs-action.png)

What you will see: The tool step *Read the case checklist* runs first. *Could not verify* ends as *Identity not
verified, kept dormant*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Reactivate a dormant account* to see the
  instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-dormant-account-reactivation-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-dormant-account-reactivation-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
