---
layout: default
title: Reopen Review
nav_order: 2
parent: Scenarios
grand_parent: Processes
---

# Reopen review

## What this teaches

Reopening a closed case is a decision too. The same *Review and decide* process that guards a close can guard a reopen,
so that a case closed with a reason cannot quietly be put back in the queue, or back out of it, by one person.

## The demonstration data

Case key: `PRC-REOPEN-1`. Two closed cases in the *Reported* status of the *Detailed Account Financial Transactions
Cases* workflow, `PRC-REOPEN-1` and `PRC-REOPEN-2`. The reopen binding of the workflow, installed switched off, is
switched on in the demonstration data, but only while nobody has edited it, so a deliberate change is never undone.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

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

<!-- steps:decision-review -->

| Step               | Kind   | What happens                                                                                                                                            |
|--------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------|
| Requested          | Start  | A decision request is made on a case and a binding starts this process for it.                                                                          |
| Review the request | Person | Read the request and its reason. Approve it if the action should go ahead, or reject it and say why.                                                    |
| Rejected?          | Choice | Decides whether the reviewer rejected the request. A rejection goes to Reject, anything else is applied. Arrows: Rejected to Reject; Approved to Apply. |
| P7D                | Wait   | Waits seven days for the review. If nobody has reviewed the request by then it expires.                                                                 |
| Reject             | Jube   | Rejects the request and tells the person who made it. (jube.decision.reject)                                                                            |
| Apply              | Jube   | Applies the requested decision to the case, once enough people other than the requester have approved it. (jube.decision.apply)                         |
| Expire             | Jube   | Expires the request because nobody reviewed it in time. (jube.decision.expire)                                                                          |
| Rejected           | End    | The request was rejected and the person who made it was told.                                                                                           |
| Applied            | End    | The request was approved and applied to the case.                                                                                                       |
| Expired            | End    | Nobody reviewed the request in seven days, so it expired.                                                                                               |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases** and search by case key for `PRC-REOPEN-1`, then open the case.
3. Under **Decide** choose **Reopen**. Confirm the request.
4. The banner says that reopening the case is waiting for review. The case is still closed.
5. Sign out and sign in as `Reviewer`. In **Needs your action** choose the case key of `PRC-REOPEN-1`.
6. In the **Next steps** card of **Decide**, choose the tile *Next step: Review the request*.
7. Choose **Approve**, which completes the task. The case is back in the queue.
8. Repeat with `PRC-REOPEN-2`, choosing **Reject** with a **Reason**. The case stays closed.

{% comment %}SHOT id=scenario-reopen-review-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-reopen-review-needs-action.png)

What you will see: The reopen request appears on a closed case in the same way a close request appears on an open one.
Approval puts the case back in its status and the case journal records the reopening; rejection leaves it closed with
the reviewer's reason shown on the decisions card.

## What to look at afterwards

- **Process instances**, process *Review and decide*, business key the case id: outcomes *Applied* and *Rejected*.
- The Process decisions card of the workflow shows the reopen binding as enabled.

{% comment %}SHOT id=scenario-reopen-review-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-reopen-review-instances.png)

## How to reset

A reopened case can be closed again, which is itself a four eyes close (see *Four eyes close*). `PRC-REOPEN-2` was
rejected and is still closed and reopenable. Recreate the database volumes to return everything to the demonstration
state.
