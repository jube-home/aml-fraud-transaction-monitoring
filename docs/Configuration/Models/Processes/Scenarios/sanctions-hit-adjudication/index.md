---
layout: default
title: Sanctions Hit Adjudication
nav_order: 11
parent: Scenarios
grand_parent: Processes
---

# Sanctions hit adjudication

## What this teaches

A decision with a second look. An analyst decides whether a possible sanctions match is real, and a confirmed match is
checked by a different person before it is handed on. A step that Jube takes by itself, reading the case summary, comes
first so the analyst starts with the facts.

## The demonstration data

Case key: `PRC-SANCTIONS-1`. `PRC-SANCTIONS-1`, an open case in *Supervisor Review*, with an *Adjudicate a sanctions
hit* instance already running at *Adjudicate the hit*, due in four working hours. The tool step *Read the case summary*
has already run as the Administrator account.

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

<!-- steps:sanctions-hit-adjudication -->

| Step                                | Kind   | What happens                                                                                                                                                                                                                                                                                                                      |
|-------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Hit raised                          | Start  | A person starts it by hand on a case that carries a screening hit.                                                                                                                                                                                                                                                                |
| Read the case summary               | Jube   | Reads the summary of the case so the adjudicator starts with the facts in front of them. (jube.tool.CaseSummaryGet)                                                                                                                                                                                                               |
| Adjudicate the hit                  | Person | Compare the name, date of birth and country on the hit with the customer on the case. Choose Not the sanctioned party if they differ, Confirmed match if they agree, or Need more information, and say why.                                                                                                                       |
| Decision?                           | Choice | Decides from the adjudicator's choice. A confirmed match goes to a second person, a request for more information ends the process, and anything else is cleared. Arrows: Confirmed match to Confirm the match; Need more information to More information needed; Not the sanctioned party to Cleared as not the sanctioned party. |
| Confirm the match                   | Person | A colleague has confirmed a sanctions match. Check their reasoning and the evidence on the case, then choose Match confirmed or Not a match, and say why. You must be a different person from the adjudicator.                                                                                                                    |
| More information needed             | End    | The analyst could not decide and asked for more information on the case.                                                                                                                                                                                                                                                          |
| Cleared as not the sanctioned party | End    | The analyst decided the customer is not the sanctioned party, so the hit is cleared.                                                                                                                                                                                                                                              |
| Confirmed?                          | Choice | Decides whether the second person agreed. Overturned ends as cleared, anything else is a confirmed match. Arrows: Not a match to Cleared after a second look; Match confirmed to Match confirmed, hand to compliance.                                                                                                             |
| Cleared after a second look         | End    | A second person looked again and found it is not a match, so the hit is cleared.                                                                                                                                                                                                                                                  |
| Match confirmed, hand to compliance | End    | The match was confirmed by a second person and the case is handed to compliance.                                                                                                                                                                                                                                                  |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases**. **Needs your action** lists *Adjudicate the hit* for `PRC-SANCTIONS-1`. Choose the case key.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Adjudicate the hit*.
4. Under **Outcome** choose *Confirmed match*, write the **Reason (required)** and press **Done**.
5. Sign out and sign in as `Supervisor`. **Needs your action** lists *Confirm the match*; the analyst cannot do it
   because the task needs a different person.
6. In the **Next steps** card of **Decide**, choose the tile *Next step: Confirm the match*.
7. Choose *Match confirmed* with a reason and press **Done**. The process ends as *Match confirmed, hand to compliance*.
   Choose *Not a match* and it ends as *Cleared after a second look*.

{% comment %}SHOT id=scenario-sanctions-hit-adjudication-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-sanctions-hit-adjudication-needs-action.png)

What you will see: The analyst's task offers three outcomes, each needing a reason. A confirmed match creates a second
task for the supervisor role; a clear ends the process as *Cleared as not the sanctioned party*; more information ends
it as *More information needed*.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Adjudicate a sanctions hit* to see the
  instance, its diagram with the path taken, who completed each step and the variables.
- On the instance, **Steps run by Jube** lists *Read the case summary* with its topic `jube.tool.CaseSummaryGet`.

{% comment %}SHOT id=scenario-sanctions-hit-adjudication-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-sanctions-hit-adjudication-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
