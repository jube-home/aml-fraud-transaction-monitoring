---
layout: default
title: Staying on Trail
nav_order: 5
parent: How a Run Works
grand_parent: Ask Jooby
---

# Staying on trail: noticing a run that has moved away from the request

A run that goes wrong in Ask Jooby rarely fails outright. It goes on looking busy: it sends out a specialist the plan
never asked for, writes a plan and then stops following it, keeps searching and keeps finding what it already had. Each
step is plausible, so the limits on time, calls and tokens do not notice until the run has used most of them. The drift
detector exists to notice sooner, from facts the model cannot argue with, and to do something about it in three steps
that you control.

The detector is ordinary code. It makes no model call and asks no model whether a run is on topic. It reads four things
the run already records: whether a specialist was sent out for a step of the plan, whether the plan's steps are changing
status, whether each tool call brought anything new, and whether a plan exists when one was due.

## The four signals

A signal is a fact about the run so far, counted across the main agent and every specialist it has sent out. The
detector looks at the run each time the model is about to be called.

| Signal                             | It fires when                                                                                                                                                                                                                                                                                                                                                                                              | Setting                           |
|------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------|
| A specialist the plan did not name | The main agent has sent out at least this many specialists that no open step of the plan asked for. A specialist is held back once, with a reminder to add a step or answer directly, and only a specialist sent after that counts. A repeat of an earlier task is refused outright and does not count here.                                                                                               | `AskJoobyDriftOffPlanSpawns`, 1   |
| The plan is not moving             | A plan exists, and this many model calls have passed with no step changing status and no specialist sent out for a step.                                                                                                                                                                                                                                                                                   | `AskJoobyDriftStallModelCalls`, 8 |
| Nothing new is being learned       | This many tool calls in a row brought nothing new. A call brings nothing new when it fails, when its result is the same as an earlier result in the run once spaces and capitals are ignored, when a documentation search finds only passages already given, or when its report came from a specialist the plan did not name. Writing the plan is not a tool call that learns anything and is not counted. | `AskJoobyDriftNoEvidenceCalls`, 6 |
| No plan where one was due          | The run has made more than two tool calls, or sent out a specialist, and has written no plan, while the plan setting asks for one.                                                                                                                                                                                                                                                                         | none; follows `AskJoobyPlanMode`  |

### When a signal does not count

A detector that cries wolf is worse than none, so the following are never acted on and never recorded.

- The first three model calls of a run. Nothing has had time to go wrong, and planning itself takes a call or two.
- A run that is analytics training. Training a model legitimately runs for a long time, calling the same tools while it
  waits, and so a run that names a training specialist is exempt from then on.
- A run directed by a workflow. Where the steps of a graph-directed workflow are the plan, a run that looks one up, or
  is continuing one from an earlier message, is exempt.
- A single signal while the plan is advancing. If a step changed status, or a specialist was sent out for a step, within
  the stall window, one signal on its own is ignored. Two signals together are not.
- A plan changed with a stated reason. The plan may be changed up to `AskJoobyMaxReplansPerTurn` times a run. A change
  with a reason is treated as the run finding its way again: the detector starts counting afresh from that point, and,
  in the modes that remind the run, it is allowed one more reminder.

## The ladder: observe, steer, enforce

`AskJoobyDriftMode` chooses what the detector does when it sees a signal. It is a ladder, and every rung includes the
ones below it.

| Mode    | Value | What happens                                                                                                                                                                                                                                                                                                                                                                                                                     | What it cannot do                                                          |
|---------|-------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------|
| Off     | 0     | Nothing. The detector is not run.                                                                                                                                                                                                                                                                                                                                                                                                |                                                                            |
| Observe | 1     | The detection is recorded as an event, once for each change in the set of signals, and the run carries the Drift badge. This is the default.                                                                                                                                                                                                                                                                                     | Change what the run does. It is a measurement and nothing else.            |
| Steer   | 2     | As Observe, and the first detection also sends the main agent one reminder through the same route a person's guidance takes: "You have moved away from the request: the request, quoted. You are on step 2: the step. Either finish that step, or update the plan with a reason, or answer now with what you have." It then opens a window of `AskJoobyDriftSteerWindowCalls` model calls, 4 by default, for the run to recover. | End the run. A run that ignores the reminder carries on to its normal end. |
| Enforce | 3     | As Steer, and if the window ends with the signals still present and no recovery, the run is ended with the reason Drift. It is answered from the evidence it has, in the same way as a run that reached a time limit, with a note at the end saying the run moved away from the request. A Continue is the user's choice: asking Ask Jooby to carry on starts a new run.                                                         |                                                                            |

If there is no plan when the reminder is sent, it says so and asks for the plan to be written, or for an answer now.

### What counts as recovery

After a reminder, the run recovers if any one of these happens inside the window.

- A step of the plan changes status.
- A specialist is sent out for a step the plan asked for.
- A tool call brings something new. A report from a specialist the plan did not name does not count, or a run could
  escape by sending a second wrong specialist.
- The plan is changed with a stated reason.

A run that recovers is not stopped, and the detector starts counting afresh from there. It is reminded at most once for
each time the plan is changed with a reason, plus the first. A run that drifts again after recovering is recorded but
not reminded again, and in Enforce mode it carries on to its normal end rather than being stopped, because a stop is
only ever the answer to a reminder that was ignored.

### Seeing it

{% comment %}SHOT id=ask-jooby-run-drift
     route=/administration/ask-jooby/conversations
     steps=click:Fraud rules changed this week, click:Which fraud rules changed this week and who changed them, open-tab:Events
     frame=page
     state=the page of a run that wrote a two step plan, sent out two specialists the plan did not name, was reminded of the request and was ended with the reason moved away from the request, with its Events tab open listing the detection, the reminder, the second detection that stopped it and the wrap up
     conveys=a run that moved away from the request shows the Drift badge, the signals that fired, the reminder it was sent and the point at which it was ended
     alt=The Events tab of a run showing a Moved away from the request event naming a specialist the plan did not name and a stalled plan, a Reminded of the request event, and a second detection that ended the run{% endcomment %}

![The Events tab of a run showing a Moved away from the request event naming a specialist the plan did not name and a stalled plan, a Reminded of the request event, and a second detection that ended the run](ask-jooby-run-drift.png)

On the [Ask Jooby conversations page](../Administering/ConversationSearch.html) a run that the detector saw carries the
Drift badge, which can be used as a filter, and one that was ended carries the reason "Moved away from the request" and
the Wrapped up badge. The Events tab lists, in order, each detection with the signals that fired and what was done about
them, and the reminder if one was sent. The text of the reminder is not stored on the event: it is in the conversation
transcript, where the user who asked can read it as guidance.

A second kind of event is recorded on every run whatever the drift mode: a run that is told once that it is close to a
limit, which is the nudge to answer with what it has, appears as an event naming the limit.

The signals described here also feed the grade that the chat and the Ask Jooby conversations page show for every run,
whatever the mode, as described in [Run health](RunHealth.html). The grade only informs, so it does not depend on the
mode and does not change what a run does.

## Moving up the ladder

The default is Observe, and it should stay there for as long as it takes to learn what the detector says about real use.
Steer and Enforce change what a run does, so each is a decision to be made on evidence, not on a hunch that the detector
seems sensible.

1. **Observe for a baseline.** Leave the mode at 1 for a week or two of ordinary use, and do not change another setting
   at the same time, so that what you learn is about the detector alone. Filter the Ask Jooby conversations page on the
   Drift badge, and read the runs it picked out.
2. **Label what you read.** For each run the detector flagged, decide whether it really wandered, and also read a sample
   of runs it did not flag, to find the ones it missed. Keep the two lists. Two labels are recorded for you: the Not
   what I asked badge, which is a person saying that an answer was not what they asked and so the best evidence a run
   wandered, and the Off ask badge, which is the validation pass's judgement that an answer addressed only part of the
   request (both are in [Relevance and Continue](RelevanceAndResume.html)). Neither is a label that a run was fine, and
   the monitor still has no way to record that, so keep the labels you assign yourself with the run numbers in your own
   notes.
3. **Move to Steer only when the labels support it.** A sensible bar is that the detector flagged at least 80 percent of
   the runs that really wandered, and no more than 1 percent of the runs that did not. If the detector fires on good
   runs, raise the threshold that fired, one setting at a time, using the signals named on the event, and look again.
4. **Watch Steer before trusting it.** Steer shows how often a run recovers. A reminder that is almost always followed
   by a Completed run is doing its job. A reminder that is almost never followed by recovery means the model ignores it,
   which is the case Enforce is for.
5. **Move to Enforce only after a month of Steer, on the same bar.** Enforce ends runs. Change it for one tenant first,
   where a landlord can see its runs, and keep the settings history so that a change can be reverted with one click.

A tenant may change the mode and the thresholds within their ranges, and each change is versioned in
the [settings page](../Administering/Settings.html) with its note. Moving back down the ladder is a setting change that
takes effect for the next run.

## Choosing the thresholds

A threshold should sit above what ordinary runs do, so that the signals fire only on a run that is unusual. The method
for setting one is a query over the runs that ended as Completed: for each, the number of model calls, the number of
tool calls and the number of specialists sent out that the plan did not name, and the 95th percentile of each. A
threshold is then set above the 95th percentile, so that fewer than one run in twenty that was fine would reach it.

```sql
with roots as (
  select "Id" from "AskJoobyRun"
  where "ParentAskJoobyRunId" is null and "StatusId" = 2 and coalesce("StopReasonId", 1) = 1
)
select count(*) as completed_runs,
  percentile_cont(0.95) within group (order by model_calls) as p95_model_calls,
  percentile_cont(0.95) within group (order by tool_calls) as p95_tool_calls,
  percentile_cont(0.95) within group (order by off_plan) as p95_off_plan
from (
  select roots."Id",
    (select count(*) from "AskJoobyModelCall" m join "AskJoobyRun" x on x."Id" = m."AskJoobyRunId"
      where x."Id" = roots."Id" or x."ParentAskJoobyRunId" = roots."Id") as model_calls,
    (select count(*) from "AskJoobyToolCall" c join "AskJoobyRun" x on x."Id" = c."AskJoobyRunId"
      where x."Id" = roots."Id" or x."ParentAskJoobyRunId" = roots."Id") as tool_calls,
    (select count(*) from "AskJoobyRun" x
      where x."ParentAskJoobyRunId" = roots."Id" and x."PlanAlignmentId" = 2) as off_plan
  from roots
) runs;
```

The shipped defaults (1 specialist off the plan, 8 model calls without the plan moving, 6 tool calls in a row learning
nothing and a window of 4 calls) are conservative rather than measured on any one installation. Treat them as a starting
point that Observe mode is there to test, and repeat the query after the baseline period.

## Settings

All five are in the Staying on trail group of the [settings page](../Administering/Settings.html#staying-on-trail),
where each can be seen with the value in force and its source, changed, versioned and reverted without a restart. A
tenant may change any of them within its range, and each applies from the next run.

{% comment %}SHOT id=ask-jooby-settings-drift
     route=/administration/ask-jooby-settings
     steps=fill:Find a setting=Staying on trail
     frame=page
     state=the settings list filtered to the Staying on trail group, the five settings listed with the value in force, its source and the default
     conveys=the drift thresholds and the mode are listed with their value, source and default and are opened with Edit to change them
     alt=The Ask Jooby settings list filtered to the Staying on trail group, each setting with its value in force, its source and its default{% endcomment %}

![The Ask Jooby settings list filtered to the Staying on trail group, each setting with its value in force, its source and its default](ask-jooby-settings-drift.png)

| Setting                         | Default | What it does                                                                                                                |
|---------------------------------|---------|-----------------------------------------------------------------------------------------------------------------------------|
| `AskJoobyDriftMode`             | 1       | 0 off, 1 observe, 2 steer, 3 enforce. A tenant may change it.                                                               |
| `AskJoobyDriftOffPlanSpawns`    | 1       | Specialists off the plan, after the one held back once, that count as moving away. A tenant may change it between 1 and 10. |
| `AskJoobyDriftStallModelCalls`  | 8       | Model calls with no progress on a plan before it counts as stalled. A tenant may change it between 2 and 100.               |
| `AskJoobyDriftNoEvidenceCalls`  | 6       | Tool calls in a row that learn nothing. A tenant may change it between 2 and 100.                                           |
| `AskJoobyDriftSteerWindowCalls` | 4       | Model calls the run has to recover after a reminder. A tenant may change it between 1 and 20.                               |

## Where it sits in a run

The detector runs inside the run governor, beside the limits, and uses what the run already records: the plan and the
status of its steps, the count of specialists sent out and whether each was on the plan, and the outcome of each tool
call. It is called each time the model is about to be called, anywhere in the tree of specialists, so a specialist that
wanders is seen as readily as the main agent. A reminder reaches the next model call of the main agent and of any
specialist that is running, in the way guidance from a person does. An Enforce stop uses the same wrap up as the other
limits: tools are withdrawn, the model is asked for the best answer it can give from what it has, and the closing note
says why.
