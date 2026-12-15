---
layout: default
title: Request Information and Wait for the Reply
nav_order: 3
parent: Scenarios
grand_parent: Processes
---

# Request information and wait for the reply

## What this teaches

A process that waits for the outside world. *Request information* asks a person to chase information, then waits for
whichever comes first: a reply, which a case note delivers through a hook, or three days of silence. You will see a
task, a message that wakes a waiting process, a review with choices, and the chase.

## The demonstration data

Case key: `PRC-CLOSE-3`. `PRC-CLOSE-3`, an open case in *Restricted*, with a *Request information* instance already
running and waiting at *Ask for the information*. The hook *Information received* is switched on: a note added to a case
sends the message *information-received* to the process waiting for it on that case.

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

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases** and search by case key for `PRC-CLOSE-3`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Ask for the information*.
4. Press **Done**. The process now waits at *Reply?*; **Processes on this case** says it is waiting for a reply.
5. Under **Decide** choose **Note**, write that the reply has arrived and press **Add note**.
6. Within a few seconds the hook delivers the message. **Your next step** now names *Review the reply*.
7. In the **Next steps** card of **Decide**, choose the tile *Next step: Review the reply*.
8. Under **Outcome** choose *The reply answers the question* and press **Done**. The process ends as *Reviewed*. (Choose
   *It does not* instead and the process goes to *Chase the information*.)

{% comment %}SHOT id=scenario-request-information-reply-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-request-information-reply-needs-action.png)

What you will see: Before the note, the case card says the process is waiting for a reply. After it, the review task
appears for the role. If three days pass in silence instead, the *3 days* timer starts the chase task by itself.

## What to look at afterwards

- **Process instances**: the instance of *Request information*, its history and the message that woke it.
- The diagram marks the path: *Ask for the information*, *Reply?*, *Reply received*, *Review the reply*, *Reviewed*.

{% comment %}SHOT id=scenario-request-information-reply-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-request-information-reply-instances.png)

## How to reset

Start *Request information* again by hand on the same case from **Decide**, **Start a process** once the first instance
has finished.
