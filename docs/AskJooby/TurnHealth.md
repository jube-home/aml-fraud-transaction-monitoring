---
layout: default
title: Turn Health
nav_order: 20
parent: Ask Jooby
---

# Turn health: seeing a turn that is working too hard, or going the wrong way, while it happens

Ask Jooby almost always reaches the right answer in the end. What goes wrong in real use is how much it does on the way: documentation searched again and again, tools called after there was already enough to answer, specialists sent out for a question that needed none. None of it shows in the answer, and none of it trips a limit until most of the turn's allowance has gone. Turn health makes it visible while the turn is still running, in the chat, on the runs monitor and to Ask Jooby itself.

It answers two separate questions about a turn.

| Question | Grade | What it measures |
|---|---|---|
| Is the turn going the right way? | **Level**: On track, Watching or Off track | Whether the turn is near a limit, has moved away from the request, or has earned one of the known health badges. |
| Is the effort in proportion? | **Effort**: Proportionate, Heavy or Extreme | How much searching, tool use and delegation the turn has used for what it has found. A turn can be On track, reach the right answer and still be Extreme. |

The two are kept apart on purpose. A turn that answers correctly after thirteen documentation searches is not lost, so it is not Off track, but it is the kind of turn worth looking at, so it is Extreme.

## It is arithmetic, not opinion

The grade is worked out by ordinary code from facts the turn already records. No model is called and no model is asked whether the turn is going well, because a judge that is itself a model gives a different verdict each time. The same calculation is used everywhere it appears, so the chat, the runs monitor and the tool never disagree: given the same facts they give the same grade, every time.

It is built on the two things that were already there and does not replace them. The drift detector's four signals (a specialist the plan did not name, a plan that is not moving, tool calls that bring nothing new, and no plan where one was due) are read as they are, and the health badges of the [runs monitor](RunMonitor.html) (retry loop, fan out, bounce, guard block, cut off, off ask and not what I asked) are read as they are. Turn health adds the budget meters and the effort grade on top.

## Informing, not acting

Turn health only informs. It never stops a turn, never reminds it and never changes what it may do. Whether a turn that wanders is reminded or ended is decided by the drift mode alone, which stays on Observe until you choose otherwise, as described in [Staying on trail](StayingOnTrail.html). Turning drift mode on or off does not change a turn's grade, because the grade looks at the same signals whether or not anything is done about them.

## The level

A turn is graded from its worst reason.

| Level | When |
|---|---|
| On track | Nothing below applies. |
| Watching | Any limit is used up to the watch percentage (60 by default); a drift signal has fired; a health badge has been earned; or the effort is Heavy or Extreme. |
| Off track | Any limit is used up to the off track percentage (90 by default); two drift signals have fired together; the turn was ended for moving away from the request; or the effort is Extreme and a drift signal has fired. |

The limits that count are the model calls, tool calls, documentation searches, specialists, tokens and time allowed for a turn, which are the turn limits on the [settings page](Settings.html). The depth that specialists reached is shown but never grades a turn by itself, because a specialist sending out a specialist is ordinary.

A turn that is analytics training, or that is directed by a graph workflow, is exempt from the drift signals, for the same reasons as in [Staying on trail](StayingOnTrail.html): training legitimately runs for a long time and calls the same tools while it waits. It is **not** exempt from the effort grade: every turn is graded for effort with the same thresholds, so a long training or workflow turn shows as Heavy or Extreme, and a tenant whose work legitimately needs it raises the thresholds on the [settings page](Settings.html). Until 2026-11-20 these turns were graded Proportionate whatever they spent, which hid 73 percent of the tokens in the golden asks.

### The route is a reason too

The way the turn was routed is part of the grade, because a wrong route is the one fault the rest of the turn cannot repair. **Route uncertain** is listed when the routing was decided by a model, by the safeguard that corrects a model, or by default, and not by a wording rule, by closeness in meaning, by continuity or by a pin. It is informational: it does not by itself move the turn off On track, and it is the first thing to look at when an answer missed. **Route declined** is listed, and makes the turn Watching, when the reply of the specialist says that the request is outside its scope, that it has no tool for it or that another specialist should have it. The next message is then routed afresh, never kept with that specialist. See [Routing and context](RoutingAndContext.html#when-a-route-goes-wrong).

## The effort

Each of these is counted for the turn so far and compared with its heavy threshold. A measure at the threshold is Heavy and a measure at twice the threshold, by default, is Extreme. A turn is also Extreme when three measures are Heavy at once.

| Measure | What is counted | Heavy at, by default | Setting |
|---|---|---|---|
| Documentation searches | Calls of the documentation search. A question whose answer is already known needs at most one. | 4 | `AskJoobyEffortHeavyRagSearches` |
| Tool calls | Every tool call except writing the plan and this check. | 10 | `AskJoobyEffortHeavyToolCalls` |
| Specialists | Specialists sent out, at any depth. | 4 | `AskJoobyEffortHeavyDelegations` |
| Wasted calls | The larger of the calls that repeated an earlier call with identical arguments and the calls that failed, returned the same as an earlier result once spaces and capitals are ignored, or found nothing new. | 4 | `AskJoobyEffortHeavyWastedCalls` |
| Calls after enough evidence | Calls made after the turn already held enough pieces of new evidence to answer. A piece of evidence is a tool result that brought something new. | 6 | `AskJoobyEffortHeavyCallsAfterEvidence`, with the amount that counts as enough in `AskJoobyEvidenceSufficientItems` (8) |
| Tokens for each piece of evidence | Tokens spent divided by the evidence found, judged once the turn has made three model calls. | 40,000 | `AskJoobyEffortHeavyTokensPerEvidence` |
| Specialists beyond the plan | How many more specialists were sent out than the plan has steps for, judged only when the turn wrote a plan. | 2 | `AskJoobyEffortHeavySpawnsOverPlan` |

The multiple that turns Heavy into Extreme is `AskJoobyEffortExtremeMultiplier`, 2 by default.

**There is no real corpus yet, so these defaults are conservative rather than measured.** They were chosen so that an ordinary turn, which the other pages describe as using 5 to 30 model calls and a handful of tool calls, is not graded, and a turn that does several times that is. The thresholds are expected to move once a set of golden questions with known good answers exists: the method is to run them, read the 95th percentile of each measure over the turns that were right, and set each heavy threshold just above it, exactly as for the drift thresholds in [Staying on trail](StayingOnTrail.html). Until then treat Heavy and Extreme as a reason to open the turn and look, not as a verdict. The first corpus, scripted and with no live model behind it, and the settings it points to are in [Tuning](Tuning.html).

## The meters

Beside the grade, a turn shows how much of each limit it has used: model calls, tool calls, documentation searches, specialists sent out, the depth reached, tokens and elapsed time. A meter turns amber at the watch percentage and red at the off track percentage. A meter with no limit, such as tokens when no token budget is set, is not shown.

## Where it appears

### In the chat

While a turn runs, a small chip appears under the conversation when the turn stops being On track and Proportionate, and says the level and, when it is not Proportionate, the effort. While the turn is both, there is no chip at all, so a good turn is never interrupted. Pressing the chip opens a panel with:

- the reasons, most serious first, each in a sentence rather than a code;
- one line saying what to do next: answer now, narrow the question, or stop sending out specialists;
- the meters;
- the worst level the turn reached, when it was worse than it is now;
- while the turn is still running, a Stop button and a box to steer it, which are the same actions as the Stop button and the guidance box of the chat itself, put where the reasons are.

There is no screenshot of the chip, because it exists only during a live turn and the chat of a stack with no model switched on cannot show one. The chip is read out when it changes level, is reachable from the keyboard, and does not depend on colour: the level and the effort are always written. It appears in the full chat and in the small chat in the page corner alike, and is translated into all nine languages. It stays after the turn has ended until the next message, so the person can still see why.

### On the runs monitor

The list on the [runs monitor](RunMonitor.html) has a Turn health column with the level and, when it is not Proportionate, the effort, and a note under it when the turn was worse earlier than it ended. The page of a turn shows the same grade with its reasons and meters under the summary. They are worked out from the recorded rows of the turn, so they are the same for a turn that is running now and one from last week, and a running turn is refreshed every few seconds. The thresholds and the limits the meters are measured against are those of the tenant that owns the turn, read from its settings when the page is built, so a tenant that has tightened the limits sees its own percentages in the history as well as in the chat; a landlord reading another tenant's turn sees that tenant's numbers.

{% comment %}SHOT id=ask-jooby-run-turn-health
     route=/administration/ask-jooby/runs
     steps=click:Older, wait-for:Tell me everything the platform can say about structuring
     frame=page
     state=the runs list with the demonstration turns, among them one graded Watching with Extreme effort and one Watching with Heavy effort, and the turns that moved away from the request graded Off track
     conveys=the list grades every turn, so a turn that was right but extravagant is as easy to find as one that wandered
     alt=The runs list with a Turn health column showing On track, Watching with Heavy effort, Watching with Extreme effort and Off track turns{% endcomment %}

![The runs list with a Turn health column showing On track, Watching with Heavy effort, Watching with Extreme effort and Off track turns](ask-jooby-run-turn-health.png)


{% comment %}SHOT id=ask-jooby-run-turn-health-detail
     route=/administration/ask-jooby/runs
     steps=click:Older, click:Tell me everything the platform can say about structuring
     frame=page
     state=the page of the extravagant turn, with its summary and the turn health panel listing the documentation searches, the specialists and the tool calls that made it Extreme, with the meters
     conveys=the panel says in plain words which measures made the effort Extreme and how much of each limit was used
     alt=The page of a turn with a turn health panel showing Watching and Extreme effort, the reasons that name fourteen documentation searches and nine specialists, and the meters beneath{% endcomment %}

![The page of a turn with a turn health panel showing Watching and Extreme effort, the reasons that name fourteen documentation searches and nine specialists, and the meters beneath](ask-jooby-run-turn-health-detail.png)


The latest level and effort, and the worst of each reached while the turn ran, are also stored on the turn (`HealthLevelId`, `HealthEffortId`, `PeakHealthLevelId` and `PeakHealthEffortId` on the top level run), so that tuning can count them in a query without working them out again.

### To Ask Jooby itself

Every agent has a tool named `CheckTurnHealth`. It takes nothing and changes nothing, and returns a few lines: the level and effort, the reasons, how much of each limit has been used, and one thing to do next. The tool exists so that an agent that is unsure whether to keep searching, or whether to send out another specialist, can look at the same facts the person sees before it decides. Calling it does not count as a tool call against the turn, is not counted as evidence, and cannot by itself make a turn look as though it is looping. Its result is deliberately short, because every result is sent again on each model call that follows it.

An example of what it returns for a turn that has searched the documentation thirteen times:

```
Level: Watching. Effort: Extreme.
- 13 documentation searches, where 6 is already heavy.
Used: ToolCalls 13/120, RagSearches 13/64, ModelCalls 14/150.
Next: narrow the question and stop widening the search.
```

## Settings

All twelve are in the Staying on trail group of the [settings page](Settings.html#staying-on-trail), where each can be seen with the value in force and its source, changed, versioned and reverted without a restart. A tenant may change any of them within its range, and each applies from the next turn.

| Setting | Default | What it sets |
|---|---|---|
| `AskJoobyHealthEnabled` | True | Whether turns are graded at all. When False there is no chip, no tool and nothing stored. |
| `AskJoobyHealthWatchPercent` | 60 | The share of a limit at which a turn is Watching. |
| `AskJoobyHealthOffTrackPercent` | 90 | The share of a limit at which a turn is Off track. |
| The seven heavy thresholds above | see the table | Where each effort measure turns Heavy. |
| `AskJoobyEffortExtremeMultiplier` | 2.0 | The multiple of a heavy threshold at which a measure turns Extreme. |
| `AskJoobyEvidenceSufficientItems` | 8 | How many pieces of new evidence count as enough to answer. |

## Using it to test Ask Jooby

Every turn that is tested, whether by a scripted scenario, the golden questions or a walk through the product, records its documentation searches, tool calls, specialists, tokens and effort grade, and a test report names a Heavy or Extreme turn with the measures that made it so. A golden question carries an effort budget alongside its expected answer, and a scenario asserts proportionality as well as correctness: a question whose answer is already known uses no specialist and at most one documentation search.

To see how a population of turns is doing, count the stored grades:

```sql
select coalesce("PeakHealthEffortId", 0) as peak_effort, coalesce("PeakHealthLevelId", 0) as peak_level, count(*) as turns
from "AskJoobyRun"
where "ParentAskJoobyRunId" is null and "StatusId" = 2
group by 1, 2
order by 1, 2;
```

An effort of 1 is Proportionate, 2 Heavy and 3 Extreme; a level of 1 is On track, 2 Watching and 3 Off track; 0 is a turn from before grades were stored.
