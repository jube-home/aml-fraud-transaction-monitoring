---
layout: default
title: Platform Health Review
nav_order: 9
parent: Scenarios
grand_parent: Processes
---

# Platform health review

## What this teaches

A process that asks an Ask Jooby agent a question and routes on its answer, with a start form that collects who to tell.
The agent's reply begins with a verdict of OK, DEGRADED or CRITICAL; OK ends the process, anything else becomes a task,
and CRITICAL emails first. If Ask Jooby is not available the error path takes the process to the same review task, so
the walkthrough works either way.

## The demonstration data

Case key: `PRC-CLOSE-2`. The process, its start form (*Platform health review request*) and its offers on *Restricted*
and on the workflow. No instance is in the demonstration data, because the verdict comes from a live agent that cannot
be produced in advance.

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

<!-- steps:platform-health-review -->

| Step                             | Kind   | What happens                                                                                                                                                                                                                                                             |
|----------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Health check requested           | Start  | A person starts it from a case with Start a process, naming who to tell if there is a problem.                                                                                                                                                                           |
| Assess the platform              | Jube   | Asks the Process Observer agent to review the engine, its task backlog, event queue and step outcomes, and to begin its reply with a verdict of OK, DEGRADED or CRITICAL. (jube.agent.process-observer)                                                                  |
| Verdict?                         | Choice | Decides from the agent's verdict. OK ends the process, CRITICAL emails engineering first, and anything else goes to a person to review. Arrows: OK to No action needed; Critical to Tell engineering it is critical; Degraded or unclear to Review the platform summary. |
| No action needed                 | End    | The platform is healthy, so no action is needed.                                                                                                                                                                                                                         |
| Tell engineering it is critical  | Jube   | Emails the people named when the process was started to say the platform review found a critical problem. (jube.notify.email)                                                                                                                                            |
| Review the platform summary      | Person | Read the evidence. Fix what you can, then say what you did.                                                                                                                                                                                                              |
| Escalate?                        | Choice | Decides from the reviewer's outcome. Escalate emails engineering, false alarm ends as a false alarm, and anything else ends as acknowledged. Arrows: Escalate to Tell engineering it is escalated; False alarm to False alarm; Acknowledged to Acknowledged.             |
| PT30M                            | Wait   | Waits thirty minutes for a person to review the summary. If nobody has, it is escalated.                                                                                                                                                                                 |
| Tell engineering it is escalated | Jube   | Emails the people named when the process was started to say the review was escalated or went unanswered. (jube.notify.email)                                                                                                                                             |
| False alarm                      | End    | The summary was read and judged a false alarm.                                                                                                                                                                                                                           |
| Acknowledged                     | End    | The summary was read and acknowledged.                                                                                                                                                                                                                                   |
| Escalated                        | End    | The review was escalated and engineering was told.                                                                                                                                                                                                                       |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Cases** and search by case key for `PRC-CLOSE-2`, then open the case.
3. Under **Decide** choose **Start a process**, choose *Platform health review* fill in the email address or addresses
   to tell, and press **Start**.
4. With Ask Jooby enabled the agent answers within a minute. An OK ends the process as *No action needed*. Without it,
   which is how the quickstart starts, the step stops at once with the message *Ask Jooby is not switched on, so the
   agent step could not run*, and the process carries on down the error path to *Review the platform summary*.
5. In the **Next steps** card of **Decide**, choose the tile *Next step: Review the platform summary*.
6. Under **Outcome** choose *Acknowledged*, *Escalate to engineering* or *False alarm*. Escalate and false alarm need a
   reason.

{% comment %}SHOT id=scenario-platform-health-review-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task of this scenario for the signed-in person, with the case key as a link and its due time
     conveys=the work this scenario hands to a person appears in one panel on the Cases page with the case it is about
     alt=The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time{% endcomment %}

![The Needs your action panel on the Cases page listing the task of this scenario with its case key as a link and its due time](scenario-platform-health-review-needs-action.png)

What you will see: Without Ask Jooby the instance passes through *Assess the platform* to *Review the platform summary*
within a few seconds, because the step has an error path, and the Process status page shows no incident and no backlog
for `jube.agent.process-observer`. The step records an error with the code `agent_unavailable` and the message *Ask
Jooby is not switched on, so the agent step could not run*. With it, the instance's agent run is listed under the steps.

## What to look at afterwards

- **Process instances**: the instance, the agent run and the variable `assess_verdict`.
- Silence for thirty minutes emails and ends as *Escalated*.

{% comment %}SHOT id=scenario-platform-health-review-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

![The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on](scenario-platform-health-review-instances.png)

## How to reset

Start it again by hand once the first instance has finished.
