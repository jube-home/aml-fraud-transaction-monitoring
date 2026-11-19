---
layout: default
title: Runs Monitor
nav_order: 14
parent: Ask Jooby
---

# The Ask Jooby runs monitor: seeing what every turn did and where it left the plan

Ask Jooby usually does what was asked. When it does not, the question is never "what was the answer" but "what did it do on the way, and at what point did it stop doing what was asked". The runs monitor answers that. It lists every turn that Ask Jooby has taken, across every user and every session, says how each one ended and what it cost, raises a plain badge when a turn shows a known sign of trouble, and opens any one turn to show the tree of specialists it sent out, each tool and model call, and the path it took against the plan it wrote.

It is read only. It never changes a turn, a conversation or a setting. Stopping and steering a turn that is still running belong to a later release of the same page and are not described here as available.

## Where it is and who may use it

Navigate to Administration, then Governance, then the card named Ask Jooby runs, which sits beside Agent replay. The list is at `/administration/ask-jooby/runs` and a turn is at `/administration/ask-jooby/runs/` followed by its number.

Two permissions govern it, both granted to the Administrator role by the migration that created them.

| Permission | Name | What it allows |
|---|---|---|
| 89 | Read Ask Jooby Runs | The list, the badges, the tree, the tool and model calls and the path of a turn, with the question, the task of every run, its result and every tool payload cut short. |
| 90 | Control Ask Jooby Runs | Everything above, and in addition the full text of every task, result and tool payload. Holding 90 also lets a person read, but nothing in this release acts on a turn. |

A person who holds either is shown the card. A person who holds neither is not shown it and, if sent the address, is told they do not have permission.

### What a reader of runs can and cannot see

A turn contains what the user typed and what the tools returned, which in a fraud and anti money laundering platform means customer and transaction data. The monitor is built so that reading runs is not reading conversations.

- The list shows only the first 200 characters of the question. It never shows an answer, a result or any tool payload.
- A turn opened with permission 89 shows the task and result of each run cut to 200 characters, and each tool call's arguments and result cut to 500 characters. A note says when something was cut.
- Permission 90 shows the whole text. Every time a person with 90 opens a turn, and every time they fetch the full payload of a tool call, an audit line is written naming who and which turn.
- The monitor never lists conversation titles, and never shows the messages a user and Ask Jooby exchanged beyond the question that started the turn.
- Every turn belongs to a tenant. A person sees only the turns of their own tenant. A landlord sees every tenant, with a tenant column and a tenant filter. A request for another tenant's turn is answered as not found, never as forbidden, so the page cannot be used to learn which numbers exist.

## The list

{% comment %}SHOT id=ask-jooby-runs-list
     route=/administration/ask-jooby/runs
     steps=none
     frame=page
     state=the Ask Jooby runs page showing the filter row, the count of turns running now, and the table of turns newest first with started, user, question, agent, state, duration, tokens, cost, agents sent, tool calls, plan progress and health badges
     conveys=every turn across every session is listed with how it ended, what it cost and whether it raised a health badge
     alt=The Ask Jooby runs page listing turns newest first with their state, duration, tokens, plan progress and health badges{% endcomment %}

![The Ask Jooby runs page listing turns newest first with their state, duration, tokens, plan progress and health badges](ask-jooby-runs-list.png)

Each row is one turn, newest first. From left to right:

| Column | What it shows |
|---|---|
| Started | When the turn began, in the viewer's own language and local time, with the person who asked beneath it and, for a landlord, the tenant beneath that. |
| Question | The first 200 characters of what was asked. It is a link to the turn. |
| Agent | The agent the question was routed to, and beneath it how it was routed: by a pattern, by similarity to known questions, as a continuation, by asking the model, by default, or because there were no candidates. |
| State | One of the states in the table below, and for a turn that was cut short the reason. |
| Duration | How long the whole turn took. |
| Tokens in / out / cached | Input, output and cached input tokens, summed over every model call of every run in the turn. |
| Cost | The total cost recorded for the turn, when one was recorded. |
| Agents / tool calls | How many specialists the turn sent out, at every depth, and how many tool calls the whole turn made. |
| Plan | How many steps of the plan were handed to a specialist, out of how many the plan had, and in red how many specialists were sent out that the plan did not name. |
| Health | One badge for each known sign of trouble, described in the section on health badges below. |

A line above the table says how many turns are running now. While any row is live, or the state filter is Live, the page refreshes itself every three seconds, and it stops refreshing when nothing is live.

### States

| State | Meaning |
|---|---|
| Live | The turn is still running. It started within the last two hours. |
| Completed | The turn finished normally. |
| Wrapped up | A limit cut the turn short and Ask Jooby answered from the evidence it had gathered. The reason is shown beside the state. |
| Stopped | The turn was cancelled. |
| Failed | The turn ended in an error. |
| Abandoned | The turn was recorded as running but started more than two hours ago and never finished, which means the node that was running it went away. The release that adds stopping will close these properly; until then they are only recognised. |

### The reason a turn ended

A wrapped up turn carries one of these reasons, the same names the turn governor uses, shown in the viewer's own language: steered to finish, call limit, time limit, went quiet, token budget, too many agents, too many tool calls, too deep, loop detected, too many hand backs, blocked by the guard, error, cancelled. The reasons and the limits that cause them are described in [Settings and Turn Limits](Settings.html).

### Filters

The filter row narrows the list, and the Apply button sends them. Every filter is optional and they combine.

| Filter | Narrows to |
|---|---|
| State | Turns in one state. |
| Stop reason | Turns that ended for one reason. |
| Health badge | Turns that raised one badge. Because a badge is worked out from the tool calls and runs of a turn, the server reads turns in groups until a page is filled, up to a thousand turns, and the Older button carries on from where it stopped. |
| Agent | Turns whose first agent was this agent. |
| User | Turns asked by this user. |
| Tenant number | A landlord only: turns of one tenant. |
| From, To | Turns that started within a time range. |
| Seconds at least | Turns that took at least this long. |
| Tokens at least | Turns whose input and output tokens together reach this number. |

The list is read a page at a time with the newest first, and a turn that arrives while you are reading never shifts the page you are on: the Older button asks for the turns older than the last one shown.

## Health badges

A badge is raised by rules over the recorded runs, tool calls and model calls of a turn. No model is involved, so the badge cannot be argued with, and it is the same rule the chat audit export uses, so the export, the badges and the tests cannot disagree.

| Badge | Raised when |
|---|---|
| Retry loop | One run called the same tool three or more times with identical arguments. |
| Fan out | One run sent out more than five specialists. |
| Bounce | Control came back to the same agent type two levels up instead of moving forward. |
| Off plan | A specialist was sent out that the plan did not name, or an earlier task was repeated. |
| Wrapped up | A limit cut the turn short. |
| Guard block | One guard rule fired three or more times on the conversation while the turn ran. |
| Effort without output | A run made three or more model calls and produced no result. |
| Cut off | A model call ended because it reached the token limit or a safety filter, which often causes broken tool calls and the retries that follow. |
| Routing fallback | The question fell through to the model or the no candidates tier of routing instead of matching a pattern, a similar known question or a continuation. |

Three more names are reserved and never appear yet: Drift, for a turn that moved away from the request, and Steered and Stopped by user, for the live controls. They will light up when those features are built, without the page changing.

## One turn

{% comment %}SHOT id=ask-jooby-run-path
     route=/administration/ask-jooby/runs
     steps=click:Which cases need attention this week?
     frame=page
     state=the page of one turn that wrote a three step plan and sent out specialists, showing the summary with its health badges and their explanations, the tree of runs on the left and the Path tab with the plan steps, the specialists under the step they served, and the specialist that was not on the plan
     conveys=the path shows the plan, what was done under each step and the point at which the turn left the plan
     alt=The page of one turn showing the tree of runs, the plan steps and the specialists sent out under each step with one marked as off the plan{% endcomment %}

![The page of one turn showing the tree of runs, the plan steps and the specialists sent out under each step with one marked as off the plan](ask-jooby-run-path.png)

Choose the question in a row to open the turn. The top of the page is the summary: how it ended, who asked and when, how long it took, the tokens, the cost and the settings stamp. Beneath it each badge the turn raised is explained in a sentence, or a line says no badge was raised.

On the left is the tree of runs: the first agent, the specialists it sent out, and the specialists they sent out. Each shows its agent, how it ended, how long it took, its tokens and, for a specialist the first agent sent out, whether it was on the plan. Choosing a run in the tree narrows the tool calls and model calls on the right to that run and shows its task and result. Choosing it again clears the choice.

On the right are four tabs: Path, Tool calls, Model calls and Health.

### The path

The path is the reason the page exists. It is built from what was recorded, and it shows three things.

- **The plan, as written.** Each box along the top is a step of the last plan the turn wrote and accepted: its number, what it does, the specialist it named and, beneath, whether a specialist was handed it. A step whose specialist, or the stable that owns it, was sent out shows as handed over. A step nobody was sent out for shows as no evidence, which does not mean it was not done: a step the first agent answered itself leaves no mark.
- **What was done under each step.** A dot for each specialist sent out sits under the step it served. Hover a dot to see its name and how it ended, and choose it to open that run in the tree. Tool calls the first agent made itself and each plan that was written are listed in time order in the list under the picture, with the number of the step each served where there is one.
- **Where it left the plan.** A specialist that the plan did not name, or that repeated the task an earlier one had been given, is drawn in a separate lane marked off the plan, and a dashed line is drawn up to the first of them. The sentence under the picture names it, gives the reason, and says how the turn ended, so that the question "what did it do just before it was cut off" has an answer.

A thin strip at the bottom of the picture lays the same items on a time line from the first to the last.

A turn that wrote no plan says so, and still lists every specialist it sent out. A plan that was refused, for example because it named a specialist its owner may not hand to, is listed and marked refused, and never counts as the plan in force. When a turn wrote more than one plan, a specialist is judged against the plan that was in force when it was sent out.

#### How a specialist is judged against the plan

1. If an earlier specialist of the same type was given the same task, ignoring case and spaces, it is a repeat.
2. Otherwise, if a step names this specialist exactly, it is on the plan at that step.
3. Otherwise, if the specialist, or the stable it belongs to, is the stable of a step, it is on the plan at the first such step. This is how a plan that names a specialist and a turn that hands the work to that specialist's stable still match.
4. Otherwise it is off the plan.

A step also counts as handed over when its named specialist ran beneath the stable that the first agent sent out. A turn with no plan in force is never judged.

This version of the path is rebuilt after the event from the arguments of the plan tool, the specialist tool calls and the child runs. A step carries no recorded status of its own, which is why it shows handed over or no evidence and not done or blocked. When the plan itself becomes recorded state, the same page will show each step's real status.

### Tool calls, model calls and health

The Tool calls tab lists each tool call in time order with its tool, how it ended, how long it took, and its arguments and result. Anything cut is marked, and a person with permission 90 gets a Show in full button on it that fetches the whole payload. The Model calls tab lists each model call with its tokens, how it finished, how long it took and how long before the first output. The Health tab lists each finding with the run it concerns and how often it happened, and any guard rejections on the conversation while the turn ran.

{% comment %}SHOT id=ask-jooby-run-health
     route=/administration/ask-jooby/runs
     steps=click:List every variable of the fraud model with its type., open-tab:Health
     frame=page
     state=the page of a turn that called the same tool three times with identical arguments and had a model call cut off, with its Health tab open listing the retry loop and the cut off finding beside the run each concerns
     conveys=a badge is always backed by a finding that names the tool or agent and the run it came from
     alt=The Health tab of a turn listing a retry loop finding for the same query tool called three times and a cut off finding{% endcomment %}

![The Health tab of a turn listing a retry loop finding for the same query tool called three times and a cut off finding](ask-jooby-run-health.png)

## Reading the monitor to keep Ask Jooby on trail

The monitor is built for a particular habit: change one thing, then look at what the turns did.

1. Note the settings stamp of a turn, from its summary. Two turns with the same stamp ran under identical settings.
2. Change one setting on the [settings page](Settings.html). The stamp of the next turns will be different.
3. Return to the list. Filter by a badge you care about, for example Off plan or Wrapped up, and compare how many turns raise it before and after, and what the badge names in the path of a turn that raised it.

Useful comparisons:

- **A turn that wanders.** Open one that raised Off plan. The path shows the first specialist the plan did not name. If it is always the same one, the plan's wording or the question's routing is the cause, not the limits.
- **A turn that is cut off.** Filter to Wrapped up and read the reasons. A run of call limits means turns are going round in circles. A run of time limits with few calls means a slow tool or model.
- **A turn that is expensive.** Look down the tokens column. A high cached share means the prompt prefix is being reused; a low one means each call pays for the whole prompt again.
- **A routing that falls through.** The Routing fallback badge counts turns that went to the model for routing. A rising count after adding agents means their routing examples need attention.

## Reference

| Item | Value |
|---|---|
| Page | `/administration/ask-jooby/runs`, and `/administration/ask-jooby/runs/{turn}` for one turn |
| Permissions | 89 Read Ask Jooby Runs, 90 Control Ask Jooby Runs, both granted to Administrator |
| API | `GET /api/AskJoobyRunMonitor` for the list, `GET /api/AskJoobyRunMonitor/Live` for the running turns, `GET /api/AskJoobyRunMonitor/{turn}` for one turn, `GET /api/AskJoobyRunMonitor/{turn}/ToolCalls/{call}` for the full payload of one tool call, which needs permission 90 |
| Question excerpt | 200 characters |
| Task and result excerpt without permission 90 | 200 characters |
| Tool payload excerpt without permission 90 | 500 characters |
| Page size | 25 by default, at most 100 |
| Live window | A turn is live for two hours after it starts; after that a turn still recorded as running is shown as Abandoned |
| Refresh | Every three seconds while a live turn is shown |
| Filter by badge | Reads up to a thousand turns to fill a page |
