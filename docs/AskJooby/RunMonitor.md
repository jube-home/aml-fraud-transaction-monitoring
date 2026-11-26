---
layout: default
title: Runs Monitor
nav_order: 14
parent: Ask Jooby
---

# The Ask Jooby runs monitor: seeing what every turn did and where it left the plan

Ask Jooby usually does what was asked. When it does not, the question is never "what was the answer" but "what did it do on the way, and at what point did it stop doing what was asked". The runs monitor answers that. It lists every turn that Ask Jooby has taken, across every user and every session, says how each one ended and what it cost, raises a plain badge when a turn shows a known sign of trouble, and opens any one turn to show the tree of specialists it sent out, each tool and model call, and the path it took against the plan it wrote.

Reading never changes a turn, a conversation or a setting. A person who holds the control permission can also act on a turn that is still running: stop it, and send it guidance, from the page of that turn. The person who asked a question can do the same to their own turn from the chat. Both work whichever server happens to be running the turn, and are described in [Stopping and steering a turn that is running](#stopping-and-steering-a-turn-that-is-running).

## Where it is and who may use it

Navigate to Administration, then Ask Jooby, then the card named Ask Jooby runs, which sits beside Ask Jooby conversations. The list is at `/administration/ask-jooby/runs` and a turn is at `/administration/ask-jooby/runs/` followed by its number.

Two permissions govern it, both granted to the Administrator role by the migration that created them.

| Permission | Name | What it allows |
|---|---|---|
| 89 | Read Ask Jooby Runs | The list, the badges, the tree, the tool and model calls and the path of a turn, with the question, the task of every run, its result and every tool payload cut short. |
| 90 | Control Ask Jooby Runs | Everything above, and in addition the full text of every task, result and tool payload, and the right to stop or steer any turn that is running in the tenant (a landlord: in any tenant). |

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
| Agent | The agent the question was routed to, and beneath it how it was routed: by a pattern, by similarity to known questions, as a continuation of an unfinished workflow, as a follow up to the turn before (see [Routing and context](RoutingAndContext.html)), by asking the model, by default, or because there were no candidates. |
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
| Live | The turn is running now. The server running it writes a heartbeat about every ten seconds, and a turn is live while its latest heartbeat is no more than thirty seconds old. How long ago the turn started does not matter. |
| Completed | The turn finished normally. |
| Wrapped up | A limit cut the turn short and Ask Jooby answered from the evidence it had gathered. The reason is shown beside the state. |
| Stopped | Someone pressed Stop, or the turn was cancelled. A stop that Ask Jooby answered shows the reason Stopped by request; a stop that had to be forced shows Cancelled. |
| Failed | The turn ended in an error. |
| Abandoned | The turn was recorded as running but its heartbeat stopped, which means the server that was running it went away. The page shows it as abandoned after thirty seconds without a heartbeat, and a sweep that runs every minute on each server closes it properly after a minute, recording the reason Abandoned, marking its open runs and tool calls as failed and leaving everything else as it was. |

### The reason a turn ended

A wrapped up turn carries one of these reasons, the same names the turn governor uses, shown in the viewer's own language: steered to finish, call limit, time limit, went quiet, token budget, too many agents, too many tool calls, too deep, loop detected, too many hand backs, blocked by the guard, error, cancelled, stopped by request, moved away from the request, abandoned. The reasons and the limits that cause them are described in [Settings and Turn Limits](Settings.html).

### Filters

The filter row narrows the list, and the Apply button sends them. Every filter is optional and they combine.

| Filter | Narrows to |
|---|---|
| State | Turns in one state, sent as `stateId`. |
| Stop reason | Turns that ended for one reason, sent as `stopReasonId`. |
| Health badge | Turns that raised one badge, sent as `healthFlagId`. Because a badge is worked out from the tool calls and runs of a turn, the server reads turns in groups until a page is filled, up to a thousand turns, and the Older button carries on from where it stopped. |
| Agent | Turns whose first agent was this agent. |
| User | Turns asked by this user. |
| Tenant number | A landlord only: turns of one tenant. |
| From, To | Turns that started within a time range. |
| Seconds at least | Turns that took at least this long. |
| Tokens at least | Turns whose input and output tokens together reach this number. |

The three filters that choose from a list travel as identifiers, as every other category does, and an identifier that is not on the list below is refused with a 400 naming the member, never ignored. The page sends them when a choice is made, and the running turns that it polls are the state with identifier 1.

| Member | Identifiers |
|---|---|
| `stateId` | 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned |
| `stopReasonId` | 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped, 16 Drift, 17 Abandoned |
| `healthFlagId` | 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk, 8192 NotWhatIAsked; one badge at a time |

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
| Routing fallback | The question fell through to the model or the no candidates tier of routing instead of matching a pattern, a similar known question, a continuation or a follow up. |
| Off ask | The validation pass judged that the answer addressed only part of the request, or did not address it. |
| Not what I asked | The person who asked flagged the answer as not what they asked. |

The Off ask badge and the Not what I asked badge are explained in [Relevance and Continue](RelevanceAndResume.html): the first is a verdict by the validation pass and the second is a flag by the person who asked. The Drift badge appears on a turn the drift detector saw move away from the request, whether it only recorded the fact, reminded the turn or ended it. [Staying on trail](StayingOnTrail.html) explains the signals behind it. The badges Steered and Stopped by user are live too: Steered appears on a turn that was sent guidance while it ran, and Stopped by user on a turn that someone stopped.

Beside the badges, every turn carries a grade for whether it is going the right way (On track, Watching or Off track) and for whether its effort is in proportion (Proportionate, Heavy or Extreme), in a Turn health column on the list and in a panel with its reasons and meters on the page of a turn. It is the same grade the chat shows while the turn runs, and it only informs. [Turn health](TurnHealth.html) explains how it is worked out.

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

On the right are five tabs: Path, Tool calls, Model calls, Health and Events.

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

These four rules are how turns from before the alignment was recorded are judged. A specialist started since then carries the judgement made in code when it was started, with the step it served, and the monitor shows that. The same page also lists a repeat that was refused, a specialist held back once for not being in the plan, and a request refused because one agent had already sent out its allowance, each as an item of its own named for the specialist. A refused repeat counts towards Off plan. See [Sending specialists out](Delegation.html).

The plan is recorded as it is written and updated (see [The plan and the anchor](TurnPlan.html)), so each step shows the status Jooby gave it, not started, in progress, reported to check, done, blocked or skipped, and a list under the picture gives each revision of the plan with the reason for any replan. A refused replan or a refused unplanned handover is listed as an item of its own. The tool calls and specialists are still rebuilt from what was recorded. A turn that was run before plans were recorded as events has no statuses of its own, so its steps show handed over or no evidence, as they always did.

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

### Events

The Events tab lists what was done to the turn from outside while it ran, and what the turn's own controls did, in order: each stop requested, each piece of guidance sent, the moment the turn was told once that it was close to a limit, each time the drift detector saw the turn move away from the request with the signals that fired, each reminder of the request it sent, the moment the turn was wrapped up from the evidence, the verdict of the validation pass on whether the answer addressed the request, the flag a person made on the answer, and the turn it continued when it was started by Continue, which are described in [Relevance and Continue](RelevanceAndResume.html). Each line says who did it, or whom the turn ran for, and when. It never shows the text of guidance, which is in the conversation transcript where the user can read it. It also lists, after the turn has ended, a conversation summary made because the conversation had grown long, or the failure of one: Conversation summarised, with how many messages were folded in and how many were kept word for word, and Summary failed, with the reason, a timeout, an error or an empty summary. They are described in [Routing and context](RoutingAndContext.html#a-summary-that-fails-is-seen-not-skipped).

## Stopping and steering a turn that is running

{% comment %}SHOT id=ask-jooby-run-controls
     route=/administration/ask-jooby/runs
     steps=click:Explain why transaction 90412 was held
     frame=page
     state=the page of a turn that is running now, opened by a person who holds the control permission, showing the Stop button and the box for guidance above the tree of runs
     conveys=a running turn can be stopped or steered from its page, and guidance is shown to the user as coming from an administrator
     alt=The page of a running turn with a Stop button and a box for sending guidance to the turn{% endcomment %}

![The page of a running turn with a Stop button and a box for sending guidance to the turn](ask-jooby-run-controls.png)

A turn that is live shows two controls to a person who holds permission 90, above the tree of runs.

**Stop.** Choosing Stop asks for confirmation, and Yes, stop it sends the request. The turn does not simply die. Its tools are taken away, the specialists it sent out are cancelled, and Jooby is given a short time to say, from what it has already found, what is established, what could not be checked and what it would have done next. That answer reaches the user with the banner "Stopped on request", the turn is recorded with the reason Stopped by request and the badge Stopped by user, and Ask Jooby can be asked to carry on afterwards.

- The time Jooby gets to write that answer is the setting `AskJoobyWrapUpSeconds`, 45 seconds unless changed. If the model has not answered in time, or is not answering at all, nothing waits on it: a summary is built from the record of the turn without the model, listing the plan as written, the tools called and how many of them failed, and the specialists sent out, and it says plainly that it was not written by the model.
- A second Stop forces the turn to end at once. The button reads Force stop once a stop has been requested. A forced turn is recorded with the reason Cancelled, and still shows the summary built from the record.
- A stop on a turn that has already finished does nothing and says so, and changes nothing. A stop that arrives as the turn ends never carries over to the next question.

**Guidance.** Typing in the box and choosing Send guidance passes the text to the turn's next model call as something the caller has said, which takes precedence over the plan where the two disagree. The text is held to the same injection guard as a chat message, may be up to 2,000 characters, and a refusal is plain and gives no detail. Guidance is never hidden from the user: it is added to the conversation as the line "Guidance from an administrator: ..." so the person who asked can see that someone steered their turn, and the turn shows a step saying the guidance arrived. The person who asked the question can steer their own turn without permission 90, by typing in the chat while it is still answering, as before.

**Whichever server is running the turn.** Chat is not tied to one server, so a stop or a piece of guidance may be received by a different server from the one running the turn. Every stop and every piece of guidance is therefore written to the database first, and the server running the turn looks for them. Where the service change bus is available (the same Resp backed channel the settings page uses) the server running the turn is woken at once; where it is not, it looks every `AskJoobyStopPollSeconds`, two seconds unless changed. Either way each instruction is taken exactly once. For the same reason, a second message typed while a turn is running on another server is turned into guidance for that turn instead of starting a second, competing turn on the same conversation.

| Control | Who | Where |
|---|---|---|
| Stop and Steer on a turn | Permission 90, in the tenant of the turn (a landlord: any tenant) | The page of the turn |
| Stop and guidance on one's own turn | The person who asked, with the Ask Jooby permission | The chat: the Stop button, and typing while Jooby is answering |

The Stop button in the chat now asks the server to stop the turn, and keeps reading the reply so that the wrapped up answer arrives; the button then reads Force stop, and pressing it again forces the turn. If the server cannot be reached, or there is no turn to stop, the chat falls back to closing the reply as before.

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
| API | `POST /api/AskJoobyRunMonitor` for the list, with the filters and the cursor in the body, `GET /api/AskJoobyRunMonitor/Live` for the running turns, `GET /api/AskJoobyRunMonitor/{turn}` for one turn, `GET /api/AskJoobyRunMonitor/{turn}/ToolCalls/{call}` for the full payload of one tool call, which needs permission 90, `POST /api/AskJoobyRunMonitor/{turn}/Stop` and `POST /api/AskJoobyRunMonitor/{turn}/Steer` (body `{"text": "..."}`) to control a running turn, and `POST /api/AskJoobyConversation/{id}/Stop` for the owner of a conversation |
| Question excerpt | 200 characters |
| Task and result excerpt without permission 90 | 200 characters |
| Tool payload excerpt without permission 90 | 500 characters |
| Page size | 25 by default, at most 100 |
| Live | A turn is live while its heartbeat, written about every 10 seconds, is no more than 30 seconds old; after that a turn still recorded as running is shown as Abandoned and closed by the sweep a minute later |
| Settings | `AskJoobyWrapUpSeconds` (45) and `AskJoobyStopPollSeconds` (2), both on the [settings page](Settings.html) |
| Tables | `AskJoobyTurnCommand` carries each stop and steer to the server running the turn; `AskJoobyTurnEvent` records what was done to a turn; `AskJoobyRun` gains `LastActivityDate`, `StopRequestedDate`, `StopRequestedUser` and `HealthFlags`; `AskJoobyConversation` gains the claim a running turn holds |
| Refresh | Every three seconds while a live turn is shown |
| Filter by badge | Reads up to a thousand turns to fill a page |
