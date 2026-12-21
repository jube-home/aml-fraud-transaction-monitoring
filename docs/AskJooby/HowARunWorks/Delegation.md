---
layout: default
title: Sending Specialists Out
nav_order: 3
parent: How a Run Works
grand_parent: Ask Jooby
---

# Sending specialists out: the delegation policy

Ask Jooby answers some questions itself and hands others to a specialist. Handing work over is how it reaches the
platform's real operations, but it is also the easiest way for a run to go wrong: the same specialist sent twice for the
same thing, a string of specialists none of which the plan asked for, or one agent sending out specialist after
specialist when the first few answers were enough. The rules below are applied in code, at the moment a specialist is
about to be started, so they do not depend on the model remembering a sentence in its instructions.

Every rule is visible. A refusal tells the agent what to do instead and is recorded against the run, and
the [Ask Jooby conversations page](../Administering/ConversationSearch.html#the-path) shows each one on the path of the
run.

## The same task is not sent twice

Before a specialist is started, its task is compared with the tasks already given to the same kind of specialist earlier
in the run. Both tasks are reduced to their words, in lower case and without punctuation, and the share of words they
have in common, out of all the words either one uses, is worked out. At `AskJoobyDuplicateSpawnOverlap`, 0.8 unless
changed, or above, the specialist is not sent again. The agent is told that it already reported this run, and is shown
the first three lines of that report, so it can use what it already has.

A task that asks for something different, or a different kind of specialist, is never affected. Asking for a check is
allowed: give the second specialist a different task. A repeat is counted as a repeat on the path, even though no
specialist was started for it.

## One agent may send only so many

`AskJoobyMaxSpawnsPerAgent`, six unless changed, is how many specialists any one agent may start in a run. It applies
separately to the main agent and to each specialist that sends others out. The next request is refused with a reminder
to answer from the reports already received, and the run carries on. Refused requests are not counted against the
allowance. It sits beside the whole run limit on specialists, which still applies.

## A specialist the plan does not ask for is held back once

When the main agent has a [plan](RunPlan.html), a specialist is expected to serve one of its steps that is still open,
which means not started, in progress or reported but not yet checked. It matches a step that names that specialist, or
that names a specialist of the same stable.

A specialist that matches no open step is refused once, with the message to add a step with `WritePlan` or answer that
part directly. If the agent sends the same specialist again anyway, it goes, and the specialist's run is marked as off
the plan. A real change of direction is therefore never blocked, only slowed and made visible. The hold back is made
once for each kind of specialist in a run.

A run with no plan is not held back by this rule, because there is nothing to compare with.

## What the plan does when a specialist is sent

A specialist that serves a step moves that step along without the agent having to say so:

| When                        | The step becomes                   |
|-----------------------------|------------------------------------|
| The specialist is started   | In progress, if it was not started |
| The specialist reports back | Reported, to check                 |

Reported, to check is a status of its own, shown with a tilde in the plan card and in amber on the path. It is not
counted as done. It means the specialist has answered but the main agent has not yet checked the answer against the
check written in the step. The reminder the main agent receives names that step as the one it is on, and the agent marks
it done through `WritePlan` once its check passes. Each automatic move is a plan update in the run's events, marked as
made by the platform, and redraws the plan card in the chat.

## What is stored

Each specialist's run records how it related to the plan when it was started, and the step it served.

| Value | Alignment    | Meaning                                                                                                                                                         |
|-------|--------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 0     | None         | The run had no plan, or the run was sent out by a specialist rather than by the main agent.                                                                     |
| 1     | On the plan  | It matched an open step.                                                                                                                                        |
| 2     | Off the plan | It matched no open step and was sent anyway after the first attempt was held back.                                                                              |
| 3     | Repeat       | The same task was asked of the same specialist again. A repeat is refused rather than started, so this appears on the path from the run's events, not on a run. |

A run with no value shows no alignment, and the monitor then works the alignment out from the plan.

{% comment %}SHOT id=ask-jooby-run-delegation
     route=/administration/ask-jooby/conversations
     steps=click:Open cases older than a week, click:Which open cases are older than a week
     frame=page
     state=the page of a run that wrote a two step plan, sent a specialist for each step, had a repeat of the first specialist refused, and had a specialist the plan did not name held back once and then sent, showing the tree of runs with each specialist's alignment and the Path tab with the steps, the refusals and the point at which the run left the plan
     conveys=the path shows a repeated task, a specialist held back once and then sent off the plan, and steps that were moved along as specialists were sent and reported
     alt=The page of one run showing the plan steps with the specialists sent under each, a refused repeat of the first specialist, and a specialist marked as off the plan after being held back once{% endcomment %}

![The page of one run showing the plan steps with the specialists sent under each, a refused repeat of the first specialist, and a specialist marked as off the plan after being held back once](ask-jooby-run-delegation.png)

On the path, a refused repeat and a specialist held back are listed in the order they happened, named for the
specialist, with the reason beside them. The first of either is also where the path says the run left the plan, and the
run counts as off the plan in the runs list and carries the Off plan badge.

## How the main agent is told when to delegate

The main agent's instructions are written in labelled paragraphs: Delegation, Workflows, Validation, Retrieval and
grounding, SQL and R, Memory, Stopping and Answering. The delegation paragraph asks the main agent to hand work over
when a request needs live data or a change, and to answer directly when retrieved or already held knowledge covers it. A
request to do something, such as writing a rule or configuring a counter, is handed over on the first run without
researching it first.

## Settings

| Setting                         | Default | What it does                                                                          |
|---------------------------------|---------|---------------------------------------------------------------------------------------|
| `AskJoobyDuplicateSpawnOverlap` | 0.8     | The share of words two tasks must have in common to count as the same. Landlord only. |
| `AskJoobyMaxSpawnsPerAgent`     | 6       | How many specialists one agent may send out in a run. A tenant may tighten it.        |

Both are catalogued, versioned and revertible on the [settings page](../Administering/Settings.html).
