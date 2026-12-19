---
layout: default
title: The Plan and the Anchor
nav_order: 2
parent: How a Run Works
grand_parent: Ask Jooby
---

# The plan and the anchor: how Ask Jooby keeps a run on what was asked

A question that needs several calls, or that is handed to a specialist, is easy to lose. Each tool result is added to
what the model reads, the request itself sits far behind it, and a small fast model follows whatever is loudest. Ask
Jooby therefore keeps two things in code rather than leaving them to the model to remember: a **plan**, which is a short
list of steps with a status for each, and an **anchor**, a few lines added to the end of what the model reads that
restate the request and show the plan as it stands.

## The plan

For any run that will use more than two tool calls, or any delegation, Jooby writes a plan first, with two to six steps.
Each step says what it does, which specialist it is handed to (or none, if Jooby answers it), how Jooby will know it
worked, and where it stands: not started, in progress, done, blocked or skipped. A sixth status, reported to check, is
set by the platform rather than by Jooby, when a specialist has answered a step but Jooby has not yet checked it;
see [Sending specialists out](Delegation.html#what-the-plan-does-when-a-specialist-is-sent). If one search or one call
answers the question, Jooby answers directly and writes no plan.

While the run works, the step in hand is shown above the message box with its number and the number of steps. Opening
it lists every step, who has it, the time it has taken and how Jooby will know the current one is done. In the chat, a
line is written each time the run moves to another step, and a plan whose steps are all done or skipped folds to its
heading, which opens on a click.

There is one tool for this, `WritePlan`. The first call writes the plan. Every later call sends the whole list again
with the statuses brought up to date, in the manner of a to do list, so the plan is never out of step with what has been
done. Marking a step in progress, then done when its check passes, is the ordinary use, and it is never refused and
never counted against the limits below.

Changing the steps themselves, by adding, removing or rewording one, is a replan. The reason for it is given with the
call. A run may replan only `AskJoobyMaxReplansPerTurn` times, two unless changed. A replan beyond that is refused with
a message that names the step Jooby is on, the plan stays exactly as it was, and the run carries on or answers. This
stops a run that is going wrong from rewriting its own goal until it no longer matches the question.

A plan has at most `AskJoobyPlanMaxSteps` steps, eight unless changed. A stable supervisor that delegates to its own
specialists keeps its own plan in the same way.

{% comment %}SHOT id=ask-jooby-chat-plan
     route=/ask-jooby
     steps=click:Show Conversations, click:Which cases need attention this week?
     frame=viewport
     state=the Ask Jooby page with a conversation open whose run wrote a three step plan, showing the plan card in the chat with the first two steps done and the third in progress, between the question and the answer
     conveys=the plan is shown in the chat as one card that is redrawn as steps are done
     alt=An Ask Jooby conversation showing a plan card of three steps, two marked done and one in progress, with the question above it and the answer below it{% endcomment %}

![An Ask Jooby conversation showing a plan card of three steps, two marked done and one in progress, with the question above it and the answer below it](ask-jooby-chat-plan.png)

### What is shown in the chat

The plan appears in the chat as one card between the question and the answer. It shows the steps, the specialist each is
handed to, a mark for each status, how many steps are done and which revision of the plan it is. As Jooby works the card
is redrawn in place rather than a new one being added, so the chat shows one plan that moves, and when a replan changes
the steps the reason is shown beneath them. Opening an earlier conversation shows the last version of each run's plan.
The card is for reading: nothing in it can be edited.

## Whether a plan is required

`AskJoobyPlanMode` decides how firmly Jooby is held to writing a plan.

| Value | Mode                   | What happens                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                  |
|-------|------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 0     | Off                    | Jooby is not asked to plan, is not reminded of its plan, and no unplanned handover is counted. A hand over to several stables at once still needs a plan, because that gate protects the specialists, so `WritePlan` stays available to Jooby even though nothing asks for it.                                                                                                                                                                                                                                |
| 1     | Advisory (the default) | Jooby is asked to plan. A run that hands work over without a plan is allowed, and is counted.                                                                                                                                                                                                                                                                                                                                                                                                                 |
| 2     | Required               | The first handover to a specialist, or the third tool call, is refused until a plan exists. The third tool call is counted as it is asked for, so three calls asked for together are treated the same as three asked for one after another, and a search that was refused runs normally when it is asked for again after the plan is written. The refusal is made once in a run, with one message saying how to plan, and is never repeated: a model that carries on regardless is not stopped a second time. |

Advisory is the default, so nothing is refused until you choose it.

## The anchor

Once a plan exists, the model is reminded of it. The reminder is added at the very end of what the model reads, for that
one model call only. It is never saved in the conversation, it never appears in the history that is replayed, and
because it comes last it leaves the cached start of the prompt alone, so it does not make the call dearer by breaking
the cache. It is about 250 tokens: the request word for word (cut at `AskJoobyAnchorMaxAskCharacters`, 600), the plan
with each step marked, the step Jooby is on, and one line of how many model calls, tool calls and pieces of evidence
have been used against their limits.

It is added after the first tool results, after any specialist reports back, immediately after guidance arrives (in
which case the guidance stays last, so it keeps priority), and then every `AskJoobyAnchorEveryModelCalls` model calls,
four unless changed. It is never added for an agent that has written no plan, and never to a run that needed only one
call, so a short question pays nothing. `AskJoobyAnchorMode` can set it off (0), to only after a specialist reports (1),
or to the full schedule (2, the default).

## What a specialist is told

A specialist sees only the task that Jooby wrote for it, and a constraint the person stated, such as a date range or a
model, can be lost in the retelling. So every specialist now begins with the caller's original request word for word
(cut at `AskJoobyChildAskCharacters`, 800), then the part of it that is the specialist's own, then the shape of the
report wanted: what was found, the evidence, and what could not be established. A specialist that has written its own
plan is anchored in the same way as Jooby, to its assignment.

## Thinking while planning

`AskJoobyPlanningCallThinking`, off by default, lets only the first model call of the run, the one that writes the plan,
use the model's reasoning mode at the effort set for agents. Every later call is unchanged. It is a way to try whether
thinking once at the start keeps a run on trail more cheaply than thinking all the way through. Change it on its own,
note why, and compare runs before and after using the settings stamp described
in [Settings and Run Limits](../Administering/Settings.html#comparing-before-and-after).

## What the run shows

Each plan write and update is recorded against the run as an event, with the reason when there is one, and so are the
times the anchor was added and any refusal. The path of a run on
the [Ask Jooby conversations page](../Administering/ConversationSearch.html#the-path) therefore shows each step with the
status Jooby actually gave it, the list of plan revisions with the reason for each replan, and a refusal as an item of
its own.

## Settings

| Setting                          | Default | What it does                                                    |
|----------------------------------|---------|-----------------------------------------------------------------|
| `AskJoobyPlanMode`               | 1       | 0 off, 1 advisory, 2 required.                                  |
| `AskJoobyMaxReplansPerTurn`      | 2       | How many times the steps of the plan may be changed in one run. |
| `AskJoobyPlanMaxSteps`           | 8       | The most steps a plan may have.                                 |
| `AskJoobyAnchorMode`             | 2       | 0 off, 1 after a specialist reports, 2 on the full schedule.    |
| `AskJoobyAnchorEveryModelCalls`  | 4       | Model calls between reminders.                                  |
| `AskJoobyAnchorMaxAskCharacters` | 600     | Longest request quoted in a reminder.                           |
| `AskJoobyChildAskCharacters`     | 800     | Longest request passed to a specialist.                         |
| `AskJoobyPlanningCallThinking`   | False   | Whether the first call may think.                               |

All of them are catalogued, versioned and revertible on the [settings page](../Administering/Settings.html).
