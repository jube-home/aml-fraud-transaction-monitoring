---
layout: default
title: Model Change Control
nav_order: 20
parent: Scenarios
grand_parent: Processes
---

# Model change control

## What this teaches

Two reviewers for a model change: a technical review and then a risk sign-off by a different person, both approving
before the change is recorded as approved through the ordinary approval service. It shows how to attach a library
process to a model.

## The demonstration data

Case key: the demonstration model *Detailed Account Financial Transactions*. The process *Control a model change*,
approved and ready. It is not attached to the demonstration model because the model carries one binding for approving
changes and that is already *Approve a change* (see *A model change approved by a process*), so this walkthrough starts
by switching the binding, which is also how you would do it for your own model.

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

<!-- steps:model-change-control -->

| Step                       | Kind   | What happens                                                                                                                                                                                                                                           |
|----------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Sent for approval          | Start  | A change to a model is sent for approval and a binding on the model starts this process for it.                                                                                                                                                        |
| Technical review           | Person | Check what the change does, its version and its effect on the rest of the model. Approve it if it is sound, or reject it and say why.                                                                                                                  |
| Rejected?                  | Choice | Decides whether the technical reviewer rejected the change. A rejection goes to Reject, anything else goes to the risk sign-off. Arrows: Rejected by the technical reviewer to Reject the change; Approved by the technical reviewer to Risk sign-off. |
| P7D                        | Wait   | Waits seven days for the technical review. If nobody has reviewed the change by then it is left for ordinary approval.                                                                                                                                 |
| Reject the change          | Jube   | Rejects the change through the ordinary approval service with the reviewer's reason. (jube.tool.ApprovalReject)                                                                                                                                        |
| Risk sign-off              | Person | Check the change against the risk appetite and the model's purpose. Approve it if it may go live, or reject it and say why. You must be a different person from the technical reviewer.                                                                |
| Left for ordinary approval | End    | Nobody reviewed the change in time, so it is left for ordinary approval.                                                                                                                                                                               |
| Rejected                   | End    | The change was rejected and stays as it was.                                                                                                                                                                                                           |
| Rejected?                  | Choice | Decides whether the risk reviewer rejected the change. A rejection goes to Reject, anything else is approved. Arrows: Rejected by the risk reviewer to Reject the change; Approved by both reviewers to Approve the change.                            |
| P7D                        | Wait   | Waits seven days for the risk sign-off. If nobody has signed it off by then it is left for ordinary approval.                                                                                                                                          |
| Approve the change         | Jube   | Records the approval as each reviewer through the ordinary approval service, so a maker, a stale version or too few reviewers is refused. (jube.tool.ApprovalApprove)                                                                                  |
| Approved                   | End    | The change was approved and is now in force.                                                                                                                                                                                                           |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Models**, open *Detailed Account Financial Transactions* and open its Approval processes card. Open the
   approval process, or add one, choose *Control a model change* for *Process*, set *People who must complete a task* to
   2 and press **Save**.
3. Change an item that needs approval and send it for approval.
4. Open **Models**. **Waiting for you** lists *Technical review*. Expand the row and choose **Approve**.
5. Sign out and sign in as `Reviewer`. **Waiting for you** lists *Risk sign-off*; the task needs a person other than the
   technical reviewer. Expand the row and choose **Approve**.
6. The change is approved. A reject by either reviewer rejects the change; seven days of silence leaves it for ordinary
   approval.

{% comment %}SHOT id=scenario-model-change-control-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-model-change-control-needs-action.png)

What you will see: The two tasks arrive one after the other on the Models page. The tool step *Approve the change*
passes `requiredApprovers` of 2 to the approval service, so the maker and a single reviewer are still refused.

## What to look at afterwards

- **Process instances**: process *Control a model change* and the two reviews.
- Switch the binding back to *Approve a change* to return to the demonstration state.

{% comment %}SHOT id=scenario-model-change-control-waiting
     route=/models
     steps=none
     frame=section:Waiting for you
     state=the Models page with the Waiting for you panel listing the review of a change to the demonstration model with who made it
     conveys=an approval handled by a process waits for the reviewer in one panel on the Models page
     alt=The Waiting for you panel on the Models page listing the review of a change to a model{% endcomment %}

![The Waiting for you panel on the Models page listing the review of a change to a model](scenario-model-change-control-waiting.png)

## How to reset

Open the same row of the Approval processes card of the model, choose *Approve a change* for *Process* again and press
**Save**.
