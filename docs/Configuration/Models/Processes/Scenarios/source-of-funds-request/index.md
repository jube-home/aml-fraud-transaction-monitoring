---
layout: default
title: Source of Funds Request
nav_order: 12
parent: Scenarios
grand_parent: Processes
---

# Source of funds request

## What this teaches

Waiting for evidence that a case note delivers. The process asks, waits for the reply or five days of silence, looks for
similar cases by itself, and a supervisor assesses the evidence. It reuses the message *information-received*, so the
hook that already delivers replies for *Request information* wakes it as well.

## The demonstration data

Case key: `PRC-FUNDS-1`. `PRC-FUNDS-1`, an open case in *Supervisor Review*, with a *Request the source of funds*
instance running at *Send the request*.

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

<!-- steps:source-of-funds-request -->

| Step                                             | Kind   | What happens                                                                                                                                                                                                                             |
|--------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Source of funds needed                           | Start  | A person starts it by hand on a case. A case note wakes it through the Information received hook.                                                                                                                                        |
| Send the request                                 | Person | Write to the customer asking for evidence of where the funds came from, such as payslips, a sale contract or statements. Record what you asked for and when in a case note, then press Done.                                             |
| Reply?                                           | Choice | Waits for whichever happens first: a case note records the reply, or five days pass in silence. Arrows: (unnamed) to Evidence received; (unnamed) to 5 days.                                                                             |
| Evidence received                                | Wait   | The process carries on as soon as the customer sends the evidence.                                                                                                                                                                       |
| 5 days                                           | Wait   | Waits five days for the evidence. If none has arrived by then the customer is chased.                                                                                                                                                    |
| Look for similar cases                           | Jube   | Finds cases that look like this one so the assessor can see how earlier ones were settled. (jube.tool.CaseSimilarityGet)                                                                                                                 |
| Chase the customer                               | Person | The customer has not replied in five days. Contact them again, record it in a case note, then press Done.                                                                                                                                |
| Assess the evidence                              | Person | Read the evidence recorded on the case and the similar cases. Choose Source explained if it accounts for the funds, or Not explained and say what is missing.                                                                            |
| Chased                                           | End    | No evidence arrived in time and the customer was chased, so the process ends.                                                                                                                                                            |
| Explained?                                       | Choice | Decides whether the evidence explained the funds. If it did not, the case is referred to the reporting officer. Arrows: Source explained to Source of funds accepted; Not explained to Not explained, referred to the reporting officer. |
| Source of funds accepted                         | End    | The source of funds was explained to the satisfaction of the reviewer.                                                                                                                                                                   |
| Not explained, referred to the reporting officer | End    | The source of funds was not explained, so the case is referred to the reporting officer.                                                                                                                                                 |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-FUNDS-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Send the request*.
4. Press **Done**. The process waits at *Reply?*.
5. Under **Decide** choose **Note**, write that the customer sent their payslips and press **Add note**.
6. The hook wakes the process, the tool step *Look for similar cases* runs, and the review appears. Sign out and sign in
   as `Supervisor`.
7. In the **Next steps** card of **Decide**, choose the tile *Next step: Assess the evidence*.
8. Under **Outcome** choose *Source explained* and press **Done**. The process ends as *Source of funds accepted*. *Not
   explained* needs a **Reason (required)** and ends as *Not explained, referred to the reporting officer*.

{% comment %}SHOT id=scenario-source-of-funds-request-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-source-of-funds-request-needs-action.png)

What you will see: Before the note the process waits and the case card says so. After it the assessment task appears for
the supervisor role, due in eight working hours.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Request the source of funds* to see the
  instance, its diagram with the path taken, who completed each step and the variables.
- If five days pass in silence the timer starts *Chase the customer* instead; that variant needs time and is not in the
  demonstration data.

{% comment %}SHOT id=scenario-source-of-funds-request-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-source-of-funds-request-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
