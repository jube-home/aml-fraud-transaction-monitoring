---
layout: default
title: Payment Hold Release or Refusal
nav_order: 24
parent: Scenarios
grand_parent: Processes
---

# Payment hold release or refusal

## What this teaches

Where the workflow is set to require it, a payment held for review is released or refused only after two different
people have looked at it. The requirement is off until it is switched on. A held payment is a block in the archived
transaction (`hold`, in state Held, Declined, Released or Refused) together with a payment hold diary on the case;
asking to release or refuse it is a decision request, and the *Decide on a held payment* process puts it through two
reviews before it is applied.

## The demonstration data

Case key: `PRC-HOLD-1`. `PRC-HOLD-1` and `PRC-HOLD-2`, open cases in *Supervisor Review* each with one held payment and
a payment hold diary six hours ahead. The payment hold release and refusal bindings of the *Detailed Account Financial
Transactions Cases* workflow, installed pointing at *Review and decide* and switched off, are pointed at *Decide on a
held payment* with two reviewers needed and left switched off, so a release or refusal on a case of this workflow is
applied at once until they are switched on. The demonstration model has one release hook, named *Demonstration hold
(nothing is called)*, with no release address and no refuse address, and it is chosen only for payments whose `ChannelId`
is `HoldDemo`, which is the channel of the two held payments. The smoke test configuration of a development installation
puts an unreachable catch-all hook on the same model; a payment of any other channel would be handed to that one, so
these payments name their own. Because the demonstration hook has no address, refusing records the refusal at once
without calling anything, and releasing is refused, because a release moves money in a payment system that a
demonstration does not have. The walkthrough refuses. The demonstration *Supervisor Review* status carries a checklist
item, *Second-person review*, that blocks **Save changes** in the status dialog, so a walkthrough of your own that moves
a case out of *Supervisor Review* must complete that item first, or use a case in *Restricted*, which carries no
checklist.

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

<!-- steps:payment-hold-decision -->

| Step                    | Kind   | What happens                                                                                                                                                                                                                                 |
|-------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Hold decision requested | Start  | Someone asks to release or refuse a held payment and a binding on the case workflow starts this process for it.                                                                                                                              |
| List the held payments  | Jube   | Lists the payments held on the case, with the range that held each and its deadline, so both reviewers see the same facts. (jube.tool.CaseHoldList)                                                                                          |
| First review            | Person | Read the held payment, its deadline and the reason given. Approve if the decision should go ahead, or reject it and say why. A second person reviews it after you.                                                                           |
| Rejected?               | Choice | Decides whether the first reviewer rejected the request. A rejection goes to Reject, anything else goes to the second review. Arrows: Rejected by the first reviewer to Reject the request; Approved by the first reviewer to Second review. |
| PT8H                    | Wait   | Waits eight hours for the first review. If nobody has reviewed the request by then it expires and the payment stays held.                                                                                                                    |
| Reject the request      | Jube   | Rejects the request and tells the person who made it. The payment stays held. (jube.tool.DecisionReject)                                                                                                                                     |
| Second review           | Person | The first reviewer approved the request. Read the held payment again and approve if it should go ahead, or reject it and say why.                                                                                                            |
| Expire the request      | Jube   | Expires the request because nobody reviewed it in time. The payment stays held. (jube.decision.expire)                                                                                                                                       |
| Rejected                | End    | The request was rejected and the person who made it was told.                                                                                                                                                                                |
| Rejected?               | Choice | Decides whether the second reviewer rejected the request. A rejection goes to Reject, anything else is applied. Arrows: Rejected by the second reviewer to Reject the request; Approved by both reviewers to Apply the decision.             |
| PT8H                    | Wait   | Waits eight hours for the second review. If nobody has reviewed the request by then it expires and the payment stays held.                                                                                                                   |
| Expired                 | End    | Nobody reviewed the request in time, so it expired.                                                                                                                                                                                          |
| Apply the decision      | Jube   | Applies the release or refusal to the held payment once two people other than the requester have approved it. (jube.tool.DecisionApply)                                                                                                      |
| Applied                 | End    | The decision was applied and the payment hold was dealt with.                                                                                                                                                                                |

<!-- /steps -->

## Walkthrough

Before the first step, sign in as `Administrator`, open the *Detailed Account Financial Transactions Cases* workflow in
the Models page and, on its Process decisions card, switch on the processes that decide releasing and refusing a held
payment. Switch them off again afterwards to release at once.

1. Sign in as `Supervisor`.
2. Open **Cases** and search by case key for `PRC-HOLD-1`, then open the case.
3. Under **Decide** choose **Held payment**. The held payment is listed with its state, **Due by** and **Release hook**
   (*Demonstration hold (nothing is called)*).
4. Choose **Refuse**, write a **Reason** and press **Refuse payment**.
5. The case says that refusing the held payment is waiting for review. The payment is still held.
6. Sign out and sign in as `Administrator`. **Needs your action** lists *First review*. Open the case, choose the **Next
   step** tile and then **Approve**, which completes the task.
7. Sign out and sign in as `Reviewer`. **Needs your action** lists *Second review*. Choose the **Next step** tile and
   **Approve**.
8. Open **Held payment** again. The payment is *Refused* by the requester's reason, with who and when.
9. Repeat with `PRC-HOLD-2`, but reject at *First review* with a **Reason**. The payment stays held.

{% comment %}SHOT id=scenario-payment-hold-decision-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-payment-hold-decision-needs-action.png)

What happens when a hook does have an address: refusing or releasing calls it, and a call that fails leaves the payment
held and the request *Failed*, with the reason the page reports. The message *The release hook was not called because
its address is refused by the outbound host policy* means the address is not on the allowed list: an internal receiver
must be named in `JUBE_HOOK_ALLOWED_HOSTS` or `JUBE_HOOK_ALLOWED_CIDRS`. Any other failure message names the status the
receiver returned or that it could not be reached.

What you will see: The first tool step *List the held payments* has run by itself before the first review, so both
reviewers see the same facts. Approval by both reviewers applies the refusal; a rejection at either step leaves the
payment held; eight hours without a review expires the request and leaves it held.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Decide on a held payment* to see the
  instance, its diagram with the path taken, who completed each step and the variables.
- On the case, **Held payment** shows the decision, who made it and the reason.

{% comment %}SHOT id=scenario-payment-hold-decision-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-payment-hold-decision-instances.png)

## How to reset

A refused payment cannot be refused again. Use `PRC-HOLD-2`, or recreate the database volumes to return both payments to
Held.
