---
layout: default
title: Card Fraud Confirmation with the Customer
nav_order: 17
parent: Scenarios
grand_parent: Processes
---

# Card fraud confirmation with the customer

## What this teaches

A short, time-boxed call. The analyst has an hour to reach the cardholder; no answer waits two hours and tries again,
and a denial blocks the card.

## The demonstration data

Case key: `PRC-CARD-1`. `PRC-CARD-1`, an open case in *Supervisor Review*, with a *Confirm card fraud with the customer*
instance running at *Contact the cardholder*.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Analyst`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:card-fraud-customer-confirmation -->

| Step                                        | Kind   | What happens                                                                                                                                                                                                                                                                                                                                     |
|---------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Card transaction flagged                    | Start  | A person starts it by hand on a case about a flagged card transaction.                                                                                                                                                                                                                                                                           |
| Read the transaction details                | Jube   | Reads the summary of the case so the caller can quote the amount, merchant and time to the cardholder. (jube.tool.CaseSummaryGet)                                                                                                                                                                                                                |
| Contact the cardholder                      | Person | Call the cardholder on the number held on file and quote the transaction. Choose Cardholder confirms it was them, Cardholder denies it, or No answer.                                                                                                                                                                                            |
| Answer?                                     | Choice | Decides from the call. A denial blocks the card, no answer waits and tries again, and anything else clears the case. Arrows: Cardholder denies it to Block the card and raise a dispute; No answer to 2 hours; Cardholder confirms it was them to Cleared by the cardholder.                                                                     |
| Block the card and raise a dispute          | Person | The cardholder denies the transaction. Block the card in the card system, raise a dispute and record both in a case note, then press Done.                                                                                                                                                                                                       |
| 2 hours                                     | Wait   | Waits two hours before the cardholder is tried again.                                                                                                                                                                                                                                                                                            |
| Cleared by the cardholder                   | End    | The cardholder confirmed the payments were theirs.                                                                                                                                                                                                                                                                                               |
| Card blocked                                | End    | The card was blocked and a dispute was raised.                                                                                                                                                                                                                                                                                                   |
| Try the cardholder again                    | Person | Try the cardholder again, by text message or a second number if you can. Choose Cardholder confirms it was them, Cardholder denies it, or Escalate to a supervisor.                                                                                                                                                                              |
| Answer?                                     | Choice | Decides from the second call. A denial blocks the card, escalation ends with a supervisor, and anything else clears the case. Arrows: Cardholder denies it to Block the card and raise a dispute; Escalate to a supervisor to Cardholder unreachable, escalated; Cardholder confirms it was them to Cleared by the cardholder on the second try. |
| Cardholder unreachable, escalated           | End    | The cardholder could not be reached, so a supervisor takes over.                                                                                                                                                                                                                                                                                 |
| Cleared by the cardholder on the second try | End    | The cardholder confirmed the payments on the second try.                                                                                                                                                                                                                                                                                         |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-CARD-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Contact the cardholder*.
4. Under **Outcome** choose *Cardholder denies it* and press **Done**.
5. In the **Next steps** card of **Decide**, choose the tile *Next step: Block the card and raise a dispute*.
6. Press **Done**. The process ends as *Card blocked*. Choose *No answer* instead and the process waits two hours, then
   offers *Try the cardholder again*.

{% comment %}SHOT id=scenario-card-fraud-customer-confirmation-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-card-fraud-customer-confirmation-needs-action.png)

What you will see: Three outcomes: confirmed ends as *Cleared by the cardholder*, denied goes to the block task, no
answer starts the two hour timer.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Confirm card fraud with the customer* to see
  the instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-card-fraud-customer-confirmation-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-card-fraud-customer-confirmation-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
