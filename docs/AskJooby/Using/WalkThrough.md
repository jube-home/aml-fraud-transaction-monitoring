---
layout: default
title: Walk through of an Ask Jooby process step
nav_order: 2
parent: Using Ask Jooby
grand_parent: Ask Jooby
---

# Walk through of an Ask Jooby process step

## The situation

The *Platform health review* process is the one ready-made process that asks an Ask Jooby agent a question. A person
starts it from a case, the agent step reviews the platform and answers with a first line of `VERDICT: OK`,
`VERDICT: DEGRADED` or `VERDICT: CRITICAL`, and the process routes on that line: OK ends it, CRITICAL emails engineering
and then asks a person to review, and anything else goes straight to a person. The step is a governed Ask Jooby run, run
as the person who started the process, under the same limits, settings and run health measure as a run typed into the
chat. The scenario
page [Platform health review](../../Configuration/Models/Processes/Scenarios/platform-health-review/index.md) holds the
demonstration data and the exact buttons. This page follows what each person sees on both paths, and where the run can
be found afterwards.

The effort quoted below describes the smallest possible run, one with a fixed answer and no tool calls, and says nothing
about how a live model behaves.

## Who does what

| Step | Who             | What they do                                                                                                                           | What appears, and when                                                                                                                                                                              |
|------|-----------------|----------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1    | `Administrator` | Opens case `PRC-CLOSE-2`, chooses **Decide**, **Start a process**, *Platform health review*, enters who to tell and presses **Start**. | The case **Processes** panel shows the new process within seconds, with no refresh.                                                                                                                 |
| 2    | The process     | Runs *Assess the platform* as `Administrator`.                                                                                         | Available path: the run completes. Unavailable path: the step stops at once with the modelled error `agent_unavailable`.                                                                            |
| 3    | The process     | Routes on the verdict.                                                                                                                 | With a DEGRADED verdict, so the process goes to *Review the platform summary*. On the unavailable path the error route goes to the same task.                                                       |
| 4    | `Administrator` | Opens the case and chooses the **Next step** tile in the **Next steps** card.                                                          | The **Next steps** card *Review the platform summary* appears without a refresh. Its dialog opens with **What Ask Jooby found** above the outcomes.                                                 |
| 5    | `Administrator` | Chooses *Acknowledged*, *Escalate to engineering* or *False alarm* and presses **Done**.                                               | The process ends as *Acknowledged*, *Escalated* or *False alarm*. Escalate and false alarm need a reason. If nobody acts for thirty minutes the process emails engineering and ends as *Escalated*. |

## Path one: Ask Jooby is available

What the **Next step** dialog shows is the agent's own answer, headed **What Ask Jooby found**: the verdict line and the
summary the step recorded, with a link *Open the Ask Jooby run of this step*. The reviewer reads the evidence in the
dialog, so nothing has to be looked up elsewhere. The case **Processes** panel names the same step and what the process
waits for.

Where an administrator sees it afterwards:

| Surface                                 | What it shows                                                                                                                                                                                                                                                                                                                                                                                           |
|-----------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Process instance page                   | The agent step in *Steps run by Jube*, the variables `assess_answer`, `assess_verdict`, `assess_agentStatus`, `assess_conversationId` and `assess_rootRunId`, and a link *Open the Ask Jooby run of this step* above the variables.                                                                                                                                                                     |
| Ask Jooby conversations (Ask Jooby hub) | One conversation started by a process step, with a link to the process instance. It holds one run, whose question begins *You are running as the step of a business process*, with a link *Started by process instance N* back to the instance. The row of the run shows the stop reason, duration, tokens, the number of agents and tool calls, and the health chip. The opened run has the same link. |
| Run health                              | The grade of the run, on track, watching or off track, and its effort, proportionate, heavy or extreme. See [Run health](../HowARunWorks/RunHealth.md).                                                                                                                                                                                                                                                 |

The case page has a separate card for the recommendation of the case agent, which belongs to the Case agent feature and
is not written by a process. A process agent step reaches the case through its **Next step** card and the **Processes**
panel only.

## Path two: Ask Jooby is unavailable

When Ask Jooby is switched off, or has no chat client, the step does not hang and does not leave an incident. It records
the modelled error `agent_unavailable` and the process follows the error route drawn on the diagram to the same review
task, so the review still happens. The instance page shows the step with status *Modelled error*, one attempt and the
code `agent_unavailable`, and the variables `assess_agentStatus` of `Unavailable` and `assess_agentVerdictFallback` of
`true`. The **Next step** dialog reads **What Ask Jooby found** followed by *Ask Jooby was not available, so nothing has
checked this for you. Review it yourself.* No run appears on the Ask Jooby conversations page, because no run took
place.

## Effort and the run health grade

The run of the available path, with the stand-in model, used no documentation searches, no tool calls, one specialist
(the answer validator), two model calls and about 2,600 tokens, and graded **On track** and **Proportionate**. Two
demonstration runs on the same monitor grade differently and are the ones to open to see what Heavy and Extreme look
like: one with eleven tool calls and no specialists (Heavy) and one with twenty-three tool calls and nine specialists
(Extreme).

One thing to know about routing: a process agent step names its agent in its topic, and the run is handed to that agent
directly: the router is not asked and the routing record says the agent was pinned. The platform health review names the
Process Observer agent, which reads the process engine's status and task backlog for the tenant. Infrastructure agents
such as Platform Ops are not suitable, as their tools are for the landlord only. The answer of a step is shown on the
Next step dialog, the instance page and the Ask Jooby conversations page. It is never written as a case recommendation.

## Where it ends

The process ends at *No action needed*, *Acknowledged*, *False alarm*, *Escalated* or *Escalated but not emailed*. The
instance page lists the outcome, and **Process instances** lists every run.

## Scenario table

| Path                                              | Agent step                            | Next step card                                     | How it ends                                                     |
|---------------------------------------------------|---------------------------------------|----------------------------------------------------|-----------------------------------------------------------------|
| Verdict OK                                        | Completed, run linked to the instance | None                                               | *No action needed*                                              |
| Verdict DEGRADED, or a reply with no verdict line | Completed                             | Appears without a refresh, with the agent's answer | A person acknowledges, escalates or calls it a false alarm      |
| Verdict CRITICAL                                  | Completed                             | Appears after the email step                       | Emails engineering first, then a person reviews                 |
| Ask Jooby off                                     | Modelled error `agent_unavailable`    | Appears without a refresh, says nobody checked     | As for DEGRADED                                                 |
| Nobody reviews                                    | Either                                | Waits                                              | After thirty minutes emails engineering and ends as *Escalated* |

{% comment %}SHOT id=askjooby-walkthrough-next-step-card
     route=/cases
     steps=open-demo-case:PRC-CLOSE-2, open-decide-tile:Next step
     frame=dialog
     state=a case with a Platform health review waiting at Review the platform summary, with the Next step dialog open showing What Ask Jooby found
     conveys=the reviewer reads the agent's answer in the Next step dialog and can open the run
     alt=The Next step dialog of Review the platform summary with the agent's verdict and summary above the outcomes{% endcomment %}

![The Next step dialog of Review the platform summary with the agent's verdict and summary above the outcomes](askjooby-walkthrough-next-step-card.png)

