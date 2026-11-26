---
layout: default
title: Periodic KYC refresh
nav_order: 15
parent: Scenarios
grand_parent: Processes
---

# Periodic KYC refresh

## What this teaches

A long wait with a chase. The process asks for documents, waits up to fourteen days for a note that says they arrived, and re-rates the customer only if the profile review says the risk moved.

## What is seeded

Seeded key: `PRC-KYC-1`. `PRC-KYC-1`, an open case in *Supervisor Review*. No instance is running: you start it.

The demonstration seed adds all of this to every tenant that has the demonstration model, whether the database is new or already in use, and it adds it only once: editing or deleting a seeded item is never undone. Seeded processes are installed approved and run as the Administrator account, so their automatic steps work out of the box when the process engine is on, which it is in the Docker quickstart. The same first run gives the *Process Supervisor* and *Process Analyst* roles, which the `Supervisor` and `Analyst` users hold, the same access to the workflow, its statuses, actions, forms, macros, displays, filters and fields as the Administrator role has, so that every walkthrough can be followed by the person it names.

## Who signs in

- `Analyst`
- `Supervisor`

The seeded `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it must be changed at the first sign-in (see the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that runs.

<!-- steps:periodic-kyc-refresh -->
| Step | Kind | What happens |
|------|------|--------------|
| Review date reached | Start | A person starts it by hand on a case when a review date is reached. A case note wakes it through the Information received hook. |
| Request refreshed documents | Person | Ask the customer for current identification, proof of address and confirmation of the nature of their business. Record the request and date in a case note, then press Done. |
| Documents? | Choice | Waits for whichever happens first: a case note records the documents arriving, or fourteen days pass in silence. Arrows: (unnamed) to Documents received; (unnamed) to 14 days. |
| Documents received | Wait | The process carries on as soon as the customer sends the documents. |
| 14 days | Wait | Waits fourteen days for the documents. If none have arrived by then the customer is chased. |
| Update the customer profile | Person | Compare the documents with the profile. Choose Nothing has changed, Details changed once you have updated the profile, or Risk rating changed if the change affects the risk, and say why for the last. |
| Chase the customer for the documents | Person | The documents are overdue. Contact the customer again and record it in a case note, then press Done. |
| Risk changed? | Choice | Decides from the update. A change to the risk rating goes to a supervisor, a changed profile ends as updated, and anything else ends as unchanged. Arrows: Risk rating changed to Re-rate the customer; Details changed to Profile updated; Nothing has changed to Profile confirmed unchanged. |
| Chased | End | No documents arrived in time and the customer was chased, so the process ends. |
| Re-rate the customer | Person | Read the changes and set the customer's risk rating in line with policy, noting the new rating in a case note, then press Done. |
| Profile updated | End | The customer details were updated. |
| Profile confirmed unchanged | End | The reviewer confirmed that nothing about the customer has changed. |
| Customer re-rated | End | The customer was given a new risk rating. |
<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-KYC-1`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Refresh customer details periodically* and press **Start**.
4. Under **Decide** choose **Next step**. The tile reads *Next step: Request refreshed documents*.
5. Press **Done**. The process waits at *Documents?*.
6. Under **Decide** choose **Note**, record that the documents arrived and press **Add note**.
7. Under **Decide** choose **Next step**. The tile reads *Next step: Update the customer profile*.
8. Under **Outcome** choose *Risk rating changed*, write the **Reason (required)** and press **Done**.
9. Sign out and sign in as `Supervisor`. Under **Decide** choose **Next step**. The tile reads *Next step: Re-rate the customer*.
10. Press **Done**. The process ends as *Customer re-rated*.

{% comment %}SHOT id=scenario-periodic-kyc-refresh-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-periodic-kyc-refresh-needs-action.png)

What you will see: The note wakes the waiting process within seconds. *Details changed* ends as *Profile updated* and *Nothing has changed* as *Profile confirmed unchanged*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Refresh customer details periodically* to see the instance, its diagram with the path taken, who completed each step and the variables.
- Fourteen days of silence starts *Chase the customer for the documents*; that variant is not seeded.

{% comment %}SHOT id=scenario-periodic-kyc-refresh-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-periodic-kyc-refresh-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has finished, or recreate the database volumes of the stack to return the seeded case and instance to their first state.
