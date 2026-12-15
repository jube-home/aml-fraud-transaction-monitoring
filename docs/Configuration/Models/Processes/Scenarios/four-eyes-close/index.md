---
layout: default
title: Four Eyes Close
nav_order: 1
parent: Scenarios
grand_parent: Processes
---

# Four eyes close

## What this teaches

A close that needs a second pair of eyes. Closing a case in the demonstration workflow is not applied at once: it
becomes a request, a person other than the requester reviews it as a task of the *Review and decide* process, and only
an approval closes the case. A rejection, with its reason, leaves the case open and tells the requester. This is the
smallest complete use of a process: one request, one review, one outcome.

## The demonstration data

Case key: `PRC-CLOSE-1`. Two open, unassigned cases in the *Restricted* status of the *Detailed Account Financial
Transactions Cases* workflow, `PRC-CLOSE-1` and `PRC-CLOSE-2`, with no checklist items so nothing stops either being
closed. The close binding of the workflow is switched on and points at *Review and decide*. No instance is running: the
request you make starts one.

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
2. Open **Cases** and search by case key for `PRC-CLOSE-1`, then open the case.
3. Under **Decide** choose **Close**, choose a reason under **Reason for closing** and press **Close case**.
4. Read the banner on the case. It says that closing the case is waiting for review and that nothing has changed yet.
   The case is still open.
5. Sign out and sign in as `Reviewer`.
6. Open **Cases**. **Needs your action** lists *Review the request* for `PRC-CLOSE-1`. Choose the case key.
7. In the **Next steps** card of **Decide**, choose the tile *Next step: Review the request*.
8. Choose **Approve**. A decision task has no **Done**: choosing **Approve** or **Reject** completes it.
9. Open the case again. It is closed, and the history says who asked and who approved.
10. Repeat the exercise for `PRC-CLOSE-2`, but as `Reviewer` choose **Reject** and write a **Reason**. The case stays
    open, and the requester is told in the bell why it was rejected.

{% comment %}SHOT id=scenario-four-eyes-close-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-four-eyes-close-needs-action.png)

What you will see: After the request, the case page carries the review banner and **Processes on this case** shows the
running *Review and decide* instance with its diagram. After approval the case is closed; after rejection the banner is
replaced by the outcome and the reviewer's reason.

## What to look at afterwards

- Open **Administration**, then **Processes**, then **Process instances**. Search for the case key and filter on the
  process *Review and decide*: the approved one ends as *Applied* and the rejected one as *Rejected*.
- Open an instance to see the diagram with the path taken, the steps Jube ran (*Apply* or *Reject*) and the variables,
  including the reviewer's outcome.
- On the case, the decisions card lists each request, who asked, who reviewed and **Show process**.

{% comment %}SHOT id=scenario-four-eyes-close-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-four-eyes-close-instances.png)

## How to reset

Closed cases stay closed. To run it again use `PRC-CLOSE-3` or `PRC-CLOSE-4`, which are open and carry the same binding
(they already carry their own processes, which do not stop a close), or recreate the database volumes of the stack to
return every demonstration case to its first state. A request that nobody reviews expires after seven days and leaves
the case open; that variant is not in the demonstration data because it takes a week.
