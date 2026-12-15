---
layout: default
title: Adverse Media and PEP Review
nav_order: 14
parent: Scenarios
grand_parent: Processes
---

# Adverse media and PEP review

## What this teaches

A branch that depends on what is found. Adverse media goes to a seriousness check and political exposure straight to
senior approval; only a serious finding needs a different person.

## The demonstration data

Case key: `PRC-MEDIA-1`. `PRC-MEDIA-1`, an open case in *Supervisor Review*, with a *Review adverse media and PEP
findings* instance running at *Review the media and PEP findings*. The tool step *Look for similar cases* has run.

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

<!-- steps:adverse-media-and-pep-review -->

| Step                                | Kind   | What happens                                                                                                                                                                                                                                                                                                                                              |
|-------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Findings to review                  | Start  | A person starts it by hand on a case that carries screening findings.                                                                                                                                                                                                                                                                                     |
| Look for similar cases              | Jube   | Finds cases that look like this one so the reviewer can see how earlier findings were treated. (jube.tool.CaseSimilarityGet)                                                                                                                                                                                                                              |
| Review the media and PEP findings   | Person | Read each finding and its source. Choose Nothing adverse if none applies, Adverse media found for negative coverage, or Politically exposed person, and say why for the last two.                                                                                                                                                                         |
| Finding?                            | Choice | Decides from the reviewer's choice. Adverse media goes to a seriousness check, political exposure goes straight to senior approval, and anything else ends with nothing adverse. Arrows: Adverse media found to Assess how serious the finding is; Politically exposed person to Senior approval of the relationship; Nothing adverse to Nothing adverse. |
| Assess how serious the finding is   | Person | Judge how recent, reliable and relevant the coverage is. Choose Minor, note it, or Serious, escalate, and say why for the second.                                                                                                                                                                                                                         |
| Senior approval of the relationship | Person | Read the findings and decide whether the relationship may continue. You must be a different person from the reviewer.                                                                                                                                                                                                                                     |
| Nothing adverse                     | End    | The search found nothing adverse.                                                                                                                                                                                                                                                                                                                         |
| Serious?                            | Choice | Decides whether the finding is serious. A serious one goes to senior approval, anything else is noted. Arrows: Serious to Senior approval of the relationship; Minor to Minor finding noted.                                                                                                                                                              |
| Continue?                           | Choice | Decides whether senior management allowed the relationship to continue. Arrows: Decline the relationship to Relationship declined; Continue the relationship to Relationship continues.                                                                                                                                                                   |
| Minor finding noted                 | End    | A minor finding was recorded on the case and nothing more is needed.                                                                                                                                                                                                                                                                                      |
| Relationship declined               | End    | A supervisor decided the relationship should be declined.                                                                                                                                                                                                                                                                                                 |
| Relationship continues              | End    | A supervisor approved continuing the relationship.                                                                                                                                                                                                                                                                                                        |

<!-- /steps -->

## Walkthrough

1. Sign in as `Analyst`.
2. Open **Cases** and search by case key for `PRC-MEDIA-1`, then open the case.
3. In the **Next steps** card of **Decide**, choose the tile *Next step: Review the media and PEP findings*.
4. Under **Outcome** choose *Adverse media found*, write the reason and press **Done**.
5. In the **Next steps** card of **Decide**, choose the tile *Next step: Assess how serious the finding is*.
6. Choose *Serious, escalate* with a reason and press **Done**.
7. Sign out and sign in as `Supervisor`. In the **Next steps** card of **Decide**, choose the tile *Next step: Senior
   approval of the relationship*.
8. Choose *Decline the relationship* with a reason and press **Done**. The process ends as *Relationship declined*.

{% comment %}SHOT id=scenario-adverse-media-and-pep-review-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-adverse-media-and-pep-review-needs-action.png)

What you will see: A minor finding ends as *Minor finding noted*, nothing adverse as *Nothing adverse*, and political
exposure goes directly to the senior approval.

## What to look at afterwards

- **Process instances**: search for the case key and filter on the process *Review adverse media and PEP findings* to
  see the instance, its diagram with the path taken, who completed each step and the variables.

{% comment %}SHOT id=scenario-adverse-media-and-pep-review-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-adverse-media-and-pep-review-instances.png)

## How to reset

Start the process again by hand from **Decide**, **Start a process** on the same case once the first instance has
finished, or recreate the database volumes of the stack to return the demonstration case and instance to their first
state.
