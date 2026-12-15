---
layout: default
title: Two Reviews Then Decide
nav_order: 5
parent: Scenarios
grand_parent: Processes
---

# Two reviews then decide

## What this teaches

A stronger check than four eyes: two different people other than the requester must approve, one after the other, before
the action is applied. The strength is set on the binding as *People who must complete a task*, not in the diagram. Here
the action is moving a case into the *Fraudulent* status.

## The demonstration data

Case key: `PRC-TWOREVIEW-1`. `PRC-TWOREVIEW-1`, an open case in *Restricted*, a status with no checklist, so nothing
stops it being moved. The demonstration data attaches *Two reviews then decide* to the *Fraudulent* status of the
*Detailed Account Financial Transactions Cases* workflow as a status move, with two reviewers needed. The demonstration
*Supervisor Review* status carries a checklist item, *Second-person review*, that blocks **Save changes** in the status
dialog, so a walkthrough of your own that moves a case out of *Supervisor Review* must complete that item first, or use
a case in *Restricted*, which carries no checklist.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Supervisor`
- `Administrator`
- `Reviewer`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:decision-two-reviews -->

| Step          | Kind   | What happens                                                                                                                                                                                                                     |
|---------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Requested     | Start  | A decision request is made on a case and a binding that asks for two approvers starts this process for it.                                                                                                                       |
| First review  | Person | Read the request and its reason. Approve it if the action should go ahead, or reject it and say why. A second person reviews it after you.                                                                                       |
| Rejected?     | Choice | Decides whether the first reviewer rejected the request. A rejection goes to Reject, anything else goes to the second review. Arrows: Rejected by the first reviewer to Reject; Approved by the first reviewer to Second review. |
| P7D           | Wait   | Waits seven days for the first review. If nobody has reviewed the request by then it expires.                                                                                                                                    |
| Reject        | Jube   | Rejects the request and tells the person who made it. (jube.decision.reject)                                                                                                                                                     |
| Second review | Person | Read the request and its reason. The first reviewer approved it. Approve it if the action should go ahead, or reject it and say why.                                                                                             |
| Expire        | Jube   | Expires the request because nobody reviewed it in time. (jube.decision.expire)                                                                                                                                                   |
| Rejected      | End    | A reviewer rejected the request and the person who made it was told.                                                                                                                                                             |
| Rejected?     | Choice | Decides whether the second reviewer rejected the request. A rejection goes to Reject, anything else is applied. Arrows: Rejected by the second reviewer to Reject; Approved by both reviewers to Apply.                          |
| P7D           | Wait   | Waits seven days for the second review. If nobody has reviewed the request by then it expires.                                                                                                                                   |
| Expired       | End    | Nobody reviewed the request in time, so it expired.                                                                                                                                                                              |
| Apply         | Jube   | Applies the requested decision to the case, once both reviewers have approved it. (jube.decision.apply)                                                                                                                          |
| Applied       | End    | Both reviewers approved and the request was applied to the case.                                                                                                                                                                 |

<!-- /steps -->

## Walkthrough

1. Sign in as `Supervisor`.
2. Open **Cases** and search by case key for `PRC-TWOREVIEW-1`, then open the case.
3. Under **Decide** choose **Status**, choose *Fraudulent* under **Move to status** and press **Save changes**.
4. The banner says that moving the case to another status is waiting for review. The case stays in *Restricted*.
5. Sign out and sign in as `Administrator`. **Needs your action** lists *First review*. Open the case, choose the **Next
   step** tile and then **Approve**, which completes the task.
6. Sign out and sign in as `Reviewer`. **Needs your action** lists *Second review*. Choose the **Next step** tile and
   **Approve**.
7. Open the case again. It is in *Fraudulent*. Neither reviewer could have been the requester, and the second could not
   have been the first.

{% comment %}SHOT id=scenario-two-reviews-then-decide-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-two-reviews-then-decide-needs-action.png)

What you will see: After the first approval the case still has not moved and the task is for the second reviewer. A
rejection by either reviewer ends the process as *Rejected* and the case stays where it was.

## What to look at afterwards

- **Process instances**, process *Two reviews then decide*: both reviews, in order, with who completed each.
- The decisions card on the case shows *Reviewed by* both names.

{% comment %}SHOT id=scenario-two-reviews-then-decide-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-two-reviews-then-decide-instances.png)

## How to reset

Move the case back (this is a move out of *Fraudulent*, which is not bound) and repeat. Recreate the database volumes to
restore the demonstration data.
