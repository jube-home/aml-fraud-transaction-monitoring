---
layout: default
title: A Model Change Approved by a Process
nav_order: 6
parent: Scenarios
grand_parent: Processes
---

# A model change approved by a process

## What this teaches

The maker-checker approval of a change to a model, taken by a process. A change a person makes to a model is sent for
approval; the *Approve a change* process asks a different person to review it on the Models page, and the approval is
recorded through the ordinary approval service, so a maker, a stale version and someone without the permission are still
refused.

## The demonstration data

Case key: the demonstration model *Detailed Account Financial Transactions*. The demonstration model *Detailed Account
Financial Transactions* carries a switched-on approval binding to *Approve a change* with ordinary Approve and Reject
buttons left usable beside the process. No pending change is in the demonstration data, because a pending change is a
version of a particular item that only you can make; the walkthrough makes one.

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

<!-- steps:approval-review -->

| Step                       | Kind   | What happens                                                                                                                                              |
|----------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Sent for approval          | Start  | A change to a model is sent for approval and a binding on the model starts this process for it.                                                           |
| Review the change          | Person | Check the change and its version. Approve it if it should go live, or reject it and say why.                                                              |
| Rejected?                  | Choice | Decides whether the reviewer rejected the change. A rejection goes to Reject, anything else is approved. Arrows: Rejected to Reject; Approved to Approve. |
| P7D                        | Wait   | Waits seven days for the review. If nobody has reviewed the change by then it is left for ordinary approval.                                              |
| Reject                     | Jube   | Rejects the change through the ordinary approval service. (jube.approval.reject)                                                                          |
| Approve                    | Jube   | Records the approval as each reviewer, through the ordinary approval service, so a stale version or a maker is refused. (jube.approval.approve)           |
| Left for ordinary approval | End    | Nobody reviewed the change in seven days, so the process ends and the change waits for ordinary approval.                                                 |
| Rejected                   | End    | The change was rejected and stays as it was.                                                                                                              |
| Approved                   | End    | The change was approved and is now in force.                                                                                                              |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Models** and open *Detailed Account Financial Transactions*. Change an item that needs approval, for example
   the threshold of an activation rule, and send it for approval.
3. Sign out and sign in as `Reviewer`. Open **Models**. The panel **Waiting for you** lists the change with who made it.
4. Expand the row, then choose **Approve**. Rejecting needs a **Reason**.
5. Open the item again. The version is approved and live.

{% comment %}SHOT id=scenario-model-change-approval-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-model-change-approval-needs-action.png)

What you will see: The Waiting for you panel shows what is being approved in place of a case number, with the due time
of the review. Approving as the maker is refused, as is approving a version that has been edited since it was sent.

## What to look at afterwards

- **Process instances**, process *Approve a change*, business key the change.
- The decisions of a model appear in the model's history of approvals.

{% comment %}SHOT id=scenario-model-change-approval-waiting
     route=/models
     steps=none
     frame=section:Waiting for you
     state=the Models page with the Waiting for you panel listing the review of a change to the demonstration model with who made it
     conveys=an approval handled by a process waits for the reviewer in one panel on the Models page
     alt=The Waiting for you panel on the Models page listing the review of a change to a model{% endcomment %}

![The Waiting for you panel on the Models page listing the review of a change to a model](scenario-model-change-approval-waiting.png)

## How to reset

Make another change and send it for approval. For two reviewers instead of one, see *Model change control*.
