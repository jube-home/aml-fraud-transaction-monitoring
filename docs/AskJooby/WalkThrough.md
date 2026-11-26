---
layout: default
title: Walk through of an Ask Jooby process step
nav_order: 21
parent: Ask Jooby
---

# Walk through of an Ask Jooby process step

## The situation

The *Platform health review* process is the one seeded process that asks an Ask Jooby agent a question. A person starts it from a case, the agent step reviews the platform and answers with a first line of `VERDICT: OK`, `VERDICT: DEGRADED` or `VERDICT: CRITICAL`, and the process routes on that line: OK ends it, CRITICAL emails engineering and then asks a person to review, and anything else goes straight to a person. The step is a governed Ask Jooby turn, run as the person who started the process, under the same limits, settings and turn health measure as a turn typed into the chat. The scenario page [Platform health review](../Process/Scenarios/platform-health-review/index.md) holds the seeded data and the exact buttons. This page follows what each person sees on both paths, and where the turn can be found afterwards.

Two honest notes about how this walk was recorded. The agent's answer on the available path came from a small scripted stand-in for a language model that was run beside the throwaway stack, not from a live model: it always answers `VERDICT: DEGRADED` with a fixed summary, and it never calls a tool. Everything else on the path is real: the process, the engine, the governed turn, its records and every screen named below. The numbers quoted for effort therefore describe the smallest possible turn, and say nothing about how a live model behaves. The unavailable path needs no stand-in at all.

## Who does what

| Step | Who | What they do | What appears, and when |
|------|-----|--------------|------------------------|
| 1 | `Administrator` | Opens case `PRC-CLOSE-2`, chooses **Decide**, **Start a process**, *Platform health review*, enters who to tell and presses **Start**. | The case **Processes** panel shows the new process within seconds, with no refresh. |
| 2 | The process | Runs *Assess the platform* as `Administrator`. | Available path: the turn runs in about a second with the stand-in. Unavailable path: the step stops at once with the modelled error `agent_unavailable`. |
| 3 | The process | Routes on the verdict. | With the stand-in the verdict is DEGRADED, so the process goes to *Review the platform summary*. On the unavailable path the error route goes to the same task. |
| 4 | `Administrator` | Opens the case and chooses **Decide**, then **Next step**. | The **Next step** card *Review the platform summary* appears without a refresh. Its dialog opens with **What Ask Jooby found** above the outcomes. |
| 5 | `Administrator` | Chooses *Acknowledged*, *Escalate to engineering* or *False alarm* and presses **Done**. | The process ends as *Acknowledged*, *Escalated* or *False alarm*. Escalate and false alarm need a reason. If nobody acts for thirty minutes the process emails engineering and ends as *Escalated*. |

## Path one: Ask Jooby is available

What the **Next step** dialog shows is the agent's own answer, headed **What Ask Jooby found**: the verdict line and the summary the step recorded, with a link *Open the Ask Jooby run of this step*. The reviewer reads the evidence in the dialog, so nothing has to be looked up elsewhere. The case **Processes** panel names the same step and what the process waits for.

Where an administrator sees it afterwards:

| Surface | What it shows |
|---------|---------------|
| Process instance page | The agent step in *Steps run by Jube*, the variables `assess_answer`, `assess_verdict`, `assess_agentStatus`, `assess_conversationId` and `assess_rootRunId`, and a link *Open the Ask Jooby run of this step* above the variables. |
| Ask Jooby runs monitor (Ask Jooby hub) | One row for the turn, whose question begins *You are running as the step of a business process*, with a link *Started by process instance N* back to the instance. The row shows the stop reason, duration, tokens, the number of agents and tool calls, and the health chip. The run page has the same link. |
| Turn health | The grade of the turn, on track, watching or off track, and its effort, proportionate, heavy or extreme. See [Turn health](TurnHealth.md). |

The case page has a separate card for the recommendation of the case agent, which belongs to the Case agent feature and is not written by a process. A process agent step reaches the case through its **Next step** card and the **Processes** panel only. This is deliberate for now and is listed under what is not done.

## Path two: Ask Jooby is unavailable

When Ask Jooby is switched off, or has no chat client, the step does not hang and does not leave an incident. It records the modelled error `agent_unavailable` and the process follows the error route drawn on the diagram to the same review task, so the review still happens. The instance page shows the step with status *Modelled error*, one attempt and the code `agent_unavailable`, and the variables `assess_agentStatus` of `Unavailable` and `assess_agentVerdictFallback` of `true`. The **Next step** dialog reads **What Ask Jooby found** followed by *Ask Jooby was not available, so nothing has checked this for you. Review it yourself.* No run appears on the runs monitor, because no turn took place.

## Effort and the turn health grade

The turn of the available path, with the stand-in model, used no documentation searches, no tool calls, one specialist (the answer validator), two model calls and about 2,600 tokens, and graded **On track** and **Proportionate**. Two seeded demonstration turns on the same monitor grade differently and are the ones to open to see what Heavy and Extreme look like: one with eleven tool calls and no specialists (Heavy) and one with twenty-three tool calls and nine specialists (Extreme).

One thing to know about routing. A process agent step names its agent in its topic, and the turn is handed to that agent directly: the router is not asked and the routing record says the agent was pinned. The platform health review names the Process Observer agent, which reads the process engine's status and task backlog for the tenant. An infrastructure agent such as Platform Ops was the earlier choice, but its tools are for the landlord only, so a tenant run had almost nothing to read. The answer of a step is shown on the Next step dialog, the instance page and the runs monitor. It is never written as a case recommendation.

## Where it ends

The process ends at *No action needed*, *Acknowledged*, *False alarm*, *Escalated* or *Escalated but not emailed*. The instance page lists the outcome, and **Process instances** lists every run.

## Scenario table

| Path | Ask Jooby | Agent step | Verdict | Next step card | How it ended | Recorded as |
|------|-----------|------------|---------|----------------|--------------|-------------|
| Available | Scripted stand-in model | Completed, turn linked to the instance | DEGRADED | Appears without a refresh, with the agent's answer | Reached the review task in about two seconds | Walked |
| Unavailable | Off | Modelled error `agent_unavailable` | Fallback DEGRADED | Appears without a refresh, says nobody checked | Reached the review task in about two seconds | Walked |
| Available, verdict OK | Not walked | Not walked | OK | None | Ends at *No action needed* | Not walked: the stand-in only says DEGRADED |
| Available, verdict CRITICAL | Not walked | Not walked | CRITICAL | None until the email step | Emails engineering first | Not walked: needs a mail server |
| Nobody reviews | Either | Either | Either | Waits | Thirty minutes later emails and ends as *Escalated* | Not walked: real time |


{% comment %}SHOT id=askjooby-walkthrough-next-step-card
     route=/cases
     steps=open-demo-case, open-decide-tile:Next step
     frame=dialog
     state=a case with a Platform health review waiting at Review the platform summary, with the Next step dialog open showing What Ask Jooby found
     conveys=the reviewer reads the agent's answer in the Next step dialog and can open the run
     alt=The Next step dialog of Review the platform summary with the agent's verdict and summary above the outcomes{% endcomment %}

![The Next step dialog of Review the platform summary with the agent's verdict and summary above the outcomes](askjooby-walkthrough-next-step-card.png)

{% comment %}SHOT id=askjooby-walkthrough-runs-monitor
     route=/administration/ask-jooby/runs
     steps=none
     frame=page
     state=the Ask Jooby runs monitor with the turn started by a process step, its link back to the process instance and its On track grade
     conveys=a turn started by a process is found on the runs monitor with a link back to the instance
     alt=The Ask Jooby runs monitor listing a turn with the text Started by process instance and an On track chip{% endcomment %}

![The Ask Jooby runs monitor listing a turn with the text Started by process instance and an On track chip](askjooby-walkthrough-runs-monitor.png)
