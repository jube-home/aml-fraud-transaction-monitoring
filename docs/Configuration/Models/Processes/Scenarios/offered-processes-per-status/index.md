---
layout: default
title: Offered Processes per Status
nav_order: 8
parent: Scenarios
grand_parent: Processes
---

# Offered processes per status

## What this teaches

Which processes a person may start by hand is decided by a designer for each status. A status can offer its own list,
and the workflow offers a default list to every status that offers none, so a person is never shown a process that does
not belong where the case is.

## The demonstration data

Case key: `PRC-CLOSE-2`. The *Restricted* status offers *Request information*, *Escalate on breach* and *Platform health
review*. *First Line Review* offers only *Request information*. The *Detailed Account Financial Transactions Cases*
workflow offers a default list to every other status, which the demonstration data fills with the processes of these
pages.

The demonstration data holds all of this in every tenant that has the demonstration model, and editing or deleting an
item is never undone. The processes are installed approved and run as the Administrator account, so their automatic
steps work when the process engine is on, which it is in the Docker quickstart. The *Process Supervisor* and *Process
Analyst* roles, which the `Supervisor` and `Analyst` users hold, have the same access to the workflow, its statuses,
actions, forms, macros, displays, filters and fields as the Administrator role, so that every walkthrough can be
followed by the person it names.

## Who signs in

- `Administrator`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:request-information -->

| Step                    | Kind   | What happens                                                                                                                                                    |
|-------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Information needed      | Start  | A person starts it by hand on a case. A hook that correlates the message information-received delivers the reply.                                               |
| Ask for the information | Person | Contact the person who holds the information, record what you asked for and when in a case note, then press Done.                                               |
| Reply?                  | Choice | Waits for whichever happens first: the reply message arrives, or three days pass in silence. Arrows: (unnamed) to Reply received; (unnamed) to 3 days.          |
| Reply received          | Wait   | The process carries on as soon as the reply arrives, which is the information-received message sent when a note is added to the case.                           |
| 3 days                  | Wait   | Waits three days for the reply. If none has arrived by then the information is chased.                                                                          |
| Review the reply        | Person | Read the reply that arrived as a case note and decide whether it answers the question, then choose one outcome.                                                 |
| Chase the information   | Person | The reply is overdue. Contact the person again and record it in a case note, then press Done.                                                                   |
| Answered?               | Choice | Decides whether the reply answers the question. If it does not, the information is chased. Arrows: Answered to Reviewed; Not answered to Chase the information. |
| Chased                  | End    | Three days passed without a reply and the chase task was done, so the process ends.                                                                             |
| Reviewed                | End    | The reply was checked and no further chase is needed.                                                                                                           |

<!-- /steps -->

<!-- steps:escalate-on-breach -->

| Step                 | Kind   | What happens                                                                                                                                                            |
|----------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Service level missed | Start  | A case checklist item breaches its service level and a hook starts this process.                                                                                        |
| Review the breach    | Person | A case checklist item has missed its service level. Find out why, then choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over. |
| Escalate?            | Choice | Decides whether the reviewer chose to escalate. Escalate goes to a supervisor, anything else ends as reviewed. Arrows: Resolved to Reviewed; Escalate to Escalated.     |
| Reviewed             | End    | The reviewer found the breach resolved, so nothing more is needed.                                                                                                      |
| Escalated            | End    | The reviewer escalated the breach.                                                                                                                                      |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases** and search by case key for `PRC-CLOSE-2`, then open the case.
3. Under **Decide** choose **Start a process**. The list shows three processes, those of *Restricted*. Close it without
   starting anything.
4. Move the case to *First Line Review* with **Status**, **Move to status** and **Save changes**, and open **Start a
   process** again: the list now has one process.
5. Move it to *Supervisor Review* and look again: the list is the workflow default.
6. Open **Models**, open the model, open its Cases Workflows card, open the workflow and use **Processes offered to
   analysts** under its properties to change the default list, or open a status and do the same there.

{% comment %}SHOT id=scenario-offered-processes-per-status-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-offered-processes-per-status-needs-action.png)

What you will see: The list changes with the status, and a status with no process offered has no **Start a process**
tile at all.

## What to look at afterwards

- **Process map** shows every status with the processes attached to it.
- If a process is not offered, the server refuses the start and names the processes that are.

{% comment %}SHOT id=scenario-offered-processes-per-status-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-offered-processes-per-status-instances.png)

## How to reset

Move the case back to *Restricted*.
