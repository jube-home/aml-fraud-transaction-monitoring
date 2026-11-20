---
layout: default
title: Routing and Context
nav_order: 17
parent: Ask Jooby
---

# Routing and context: keeping a conversation with the right specialist

Every message to Ask Jooby is first routed to the specialist best placed to answer it. Routing looks at one message at a time, and a reply such as "yes, do that" says nothing about its own subject, so a router that reads only the message sends it to whichever specialist its few words happen to resemble. The result is a conversation that moves from specialist to specialist in the middle of a thought, and each move loses what the last one knew.

Two rules, both applied in code, keep a conversation on its subject. A message that reads as a follow up stays with the specialist that answered the turn before, and a long conversation is summarised in a way that keeps the last few messages word for word, so that what a short reply refers to is still in front of the model.

## How a message is routed

The stages are tried in this order, and the first that decides wins. The stage that decided is recorded with the turn and shown on the [runs monitor](RunMonitor.html).

| Order | Stage | Decides when |
|---|---|---|
| 0 | Pinned | The caller named the agent, as a process agent step does with the agent in its topic. The agent is used if the person may use it, the routing model is not asked and the stage is recorded as Pinned. A name the person may not use is ignored and the message is routed as usual. |
| 1 | Pattern | A wording rule matches the message outright. Direct rules send an unmistakable ask straight to the one specialist that holds its tools, such as a question about the process engine to the process observer, a note to the case notes specialist, or a case checklist to the checklist specialist, with no hand-over through a domain. The wording rules are in `Jube.AskJooby/Routing/Models/RoutingDirectRules.cs` and each is tested against golden ask wordings. The research rule follows them. |
| 2 | Continuation | A workflow directed by a graph is half done in this conversation, so the agent carrying it keeps the turn. |
| 3 | Follow up | The message reads as a follow up to the previous turn and nothing clearly points elsewhere. Described below. |
| 4 | Similarity | The message is close enough in meaning, at a score of 0.80 or above, to the example questions of one specialist. |
| 5 | Model | A model is asked to choose between the specialists, and is told what the previous turn was. |
| 6 | Default | Nothing decided, and the generalist keeps the message. |

## A follow up stays with the same specialist

When the specialist that answered the previous turn is still available to the person asking, and is a domain specialist rather than the generalist, a message is kept with it if any one of these is so.

| Reading | What counts |
|---|---|
| Short | The message is `AskJoobyStickyMaxMessageCharacters` characters or fewer, 60 unless changed. Replies such as "yes", "go ahead" or "and the other one" carry no subject of their own. |
| Pointing back | The message starts with a word of continuation, such as yes, ok, go ahead, do that, continue, and, also, then, what about, how about or why, or starts with "that" or "this", or says to do, try, apply, use, repeat, fix, explain, show, change, undo or redo "that" or "this", or names "that one" or "this one". Failing those, it is twelve words or fewer and contains one of it, them, those, these, same, above, previous, earlier, again, former or latter. |
| Close in meaning | The message is longer and does not point back, but its closeness in meaning to the example questions of that specialist is at or above `AskJoobyStickyEmbeddingFloor`, 0.6 unless changed. The floor is lower than the 0.80 needed to choose a specialist outright, because a follow up on the same subject rarely repeats its wording. |

A clear change of subject always wins over all three. When the message is close in meaning, at 0.80 or above, to the example questions of a different specialist, and closer than it is to the specialist that answered last, it is routed to that other specialist by similarity, however short it is. A short message about a new subject is therefore not trapped with the old one, and a long message that matches neither is routed on its own, through the model.

Three things never produce a follow up. The generalist is never kept, because it is what routing falls back to and keeping it would only keep a failure. A specialist that has stopped being available to the person asking is not kept. And `AskJoobyStickyRouting`, True unless changed, turns the whole stage off, so every message is routed on its own as it was before.

A domain specialist can always hand a conversation back to the generalist. The follow up stage only chooses where a turn starts.

### What the model is told

When a message reaches the model stage, the instruction to choose a specialist now also names the specialist that handled the previous turn and gives the first 300 characters of its reply, with the guidance that if the message follows on from that reply, such as agreeing, correcting it or asking for more, the same specialist is the right choice unless the subject has clearly changed. The earlier questions the model was already shown are kept. Nothing is added when there was no previous turn.

### Seeing it

{% comment %}SHOT id=ask-jooby-run-followup
     route=/administration/ask-jooby/runs
     steps=click:Yes do the same for the card model
     frame=page
     state=the page of a one line follow up turn, Yes do the same for the card model, routed to the model risk specialist at the follow up stage after an earlier turn on the same subject, with the summary line saying how it was routed
     conveys=a short follow up is kept with the specialist that answered the turn before, and the page says it was routed as a follow up
     alt=The page of a short follow up turn whose summary says it was routed to the model risk specialist as a follow up{% endcomment %}

![The page of a short follow up turn whose summary says it was routed to the model risk specialist as a follow up](ask-jooby-run-followup.png)

The summary at the top of a turn names the specialist and how it was routed, for example "Routed to model-risk as a follow up". The runs list shows the same stage beneath the specialist's name. A turn routed by this stage is not flagged as a routing fallback, because no model had to be asked.

## A long conversation is summarised without losing the thread

Past a point a conversation is too long to send in full with every message, so in the background, once a turn has finished, the older part is folded into a summary. That happens when 60 messages, or 80,000 characters, have built up since the last summary. The summary stands in for what it covers, and the messages after it follow in full.

Two things about this have changed. The most recent messages are no longer folded in, and the summary is written under fixed headings.

### The last messages stay as they were written

`AskJoobyCompactionKeepVerbatimMessages`, 6 unless changed, is how many of the most recent messages stay in the conversation exactly as written, after the summary. Before this a conversation that had just been summarised began the next turn with prose alone, so the reply to "yes, do that" had to be understood from a paraphrase of the thing it referred to. Now the last three exchanges are in front of the model as they happened.

A summary is made only when there is something older than those messages to fold in. A later summary carries the earlier summary with it, so nothing is lost between rounds, and the messages that were kept are folded in the next time, once newer ones have taken their place.

### The summary has six headings

With `AskJoobyStructuredSummary` True, the default, the model is asked to write the summary under these headings, in this order.

| Heading | What goes under it |
|---|---|
| Current goal | What the person is trying to achieve now, in a sentence or two. |
| Constraints and user instructions | Every constraint, preference or instruction stated and still in force, such as a date range, a model, a tenant or a format, in the person's own terms. |
| Established facts | What has been found or decided, each with the identifiers, such as ids, names and keys, and the data pointer it rests on, copied exactly. |
| Tried and failed | What was attempted and did not work, and why, so it is not repeated. |
| Open threads and next step | What is unanswered or half done, and the single next step. |
| Last user ask (verbatim) | The person's last request, word for word. |

The last heading is not left to the model. The text under it is copied by the platform from the conversation, cut at 2,000 characters, so it is exact however the model chose to paraphrase it. If the model leaves out one of the other headings it is added with "None recorded.", and if it writes the summary as ordinary prose, with no headings at all, the prose is kept under Established facts and the other headings are added empty, so a summary always has the same shape. With the setting False the model writes a single plain paragraph, as before, and it is stored as written.

### A summary that fails is seen, not skipped

The model has `AskJoobyCompactionTimeoutSeconds`, 60 unless changed, to write the summary. If it takes longer, fails, returns nothing, or the summary cannot be saved, the conversation is left exactly as it was, so no message is lost, the failure is written to the application log and a **Summary failed** event is recorded against the turn that triggered it. The next turn tries again.

The events are shown in the Events tab of the turn on the runs monitor.

| Event | Shown as | Detail |
|---|---|---|
| Compacted | Conversation summarised | How many messages were folded in, how many were kept word for word and the size before and after. |
| CompactionFailed | Summary failed | The reason, Timeout, Error or EmptySummary, how many messages would have been folded in and the time allowed. The text of an error is never shown; it is in the application log. |

{% comment %}SHOT id=ask-jooby-run-compaction
     route=/administration/ask-jooby/runs
     steps=click:Yes do the same for the card model, open-tab:Events
     frame=page
     state=the Events tab of the follow up turn showing one Conversation summarised event with how many messages were summarised and how many were kept word for word
     conveys=a summary made after a turn is recorded against that turn with the number of messages kept word for word
     alt=The Events tab of a turn showing a Conversation summarised event with 64 messages summarised and the last 6 kept word for word{% endcomment %}

![The Events tab of a turn showing a Conversation summarised event with 64 messages summarised and the last 6 kept word for word](ask-jooby-run-compaction.png)

{% comment %}SHOT id=ask-jooby-run-compaction-failed
     route=/administration/ask-jooby/runs
     steps=click:Why did the fraud classifier score the large card payment so highly?, open-tab:Events
     frame=page
     state=the Events tab of an earlier turn showing a Summary failed event whose reason is that the summary took longer than the 60 seconds allowed
     conveys=a summary that timed out leaves the conversation as it was and shows as an event instead of being skipped silently
     alt=The Events tab of a turn showing a Summary failed event saying the summary took longer than the 60 seconds allowed{% endcomment %}

![The Events tab of a turn showing a Summary failed event saying the summary took longer than the 60 seconds allowed](ask-jooby-run-compaction-failed.png)

A conversation that is never summarised for want of an embedding provider or a database connection string is not an event, because nothing was attempted. The application log says why.

## Settings

All six are in the Routing and context group of the [settings page](Settings.html#routing-and-context), where each can be seen with the value in force and its source, changed, versioned and reverted without a restart.

{% comment %}SHOT id=ask-jooby-settings-routing
     route=/administration/ask-jooby-settings
     steps=scroll-to:Routing and context
     frame=section:Routing and context
     state=the Routing and context group of settings with the six settings, each with its description, the default and the allowed range
     conveys=the routing and summary settings are edited in place with their ranges beside them
     alt=The Routing and context group of settings, each with a description, the default and the allowed range{% endcomment %}

![The Routing and context group of settings, each with a description, the default and the allowed range](ask-jooby-settings-routing.png)

| Setting | Default | What it does |
|---|---|---|
| `AskJoobyStickyRouting` | True | Whether a follow up is kept with the specialist that answered the turn before. A tenant may change it. |
| `AskJoobyStickyMaxMessageCharacters` | 60 | The longest message that counts as a short follow up. A tenant may change it between 10 and 400. |
| `AskJoobyStickyEmbeddingFloor` | 0.6 | The similarity that keeps a longer message with the last specialist. Landlord only. |
| `AskJoobyCompactionKeepVerbatimMessages` | 6 | How many of the most recent messages stay word for word after a summary. A tenant may change it between 2 and 40. |
| `AskJoobyStructuredSummary` | True | Whether summaries are written under the six headings. A tenant may change it. |
| `AskJoobyCompactionTimeoutSeconds` | 60 | The time the model has to write a summary. A tenant may change it between 1 and 600 seconds. |
