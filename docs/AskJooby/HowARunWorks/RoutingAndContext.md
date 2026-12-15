---
layout: default
title: Routing and Context
nav_order: 1
parent: How a Run Works
grand_parent: Ask Jooby
---

# Routing and context: keeping a conversation with the right specialist

Every message to Ask Jooby is first routed to the specialist best placed to answer it. Routing looks at one message at a
time, and a reply such as "yes, do that" says nothing about its own subject, so a router that reads only the message
sends it to whichever specialist its few words happen to resemble. The result is a conversation that moves from
specialist to specialist in the middle of a thought, and each move loses what the last one knew.

Two rules, both applied in code, keep a conversation on its subject. A message that reads as a follow up stays with the
specialist that answered the run before, and a long conversation is summarised in a way that keeps the last few messages
word for word, so that what a short reply refers to is still in front of the model.

## How a message is routed

The stages are tried in this order, and the first that decides wins. The stage that decided is recorded with the run and
shown on the [Ask Jooby conversations page](../Administering/ConversationSearch.html).

| Order | Stage        | Decides when                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
|-------|--------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 0     | Pinned       | The caller named the agent, as a process agent step does with the agent in its topic. The agent is used if the person may use it, the routing model is not asked and the stage is recorded as Pinned. A name the person may not use is ignored and the message is routed as usual.                                                                                                                                                                                                                                                                                                                                                                                   |
| 1     | Pattern      | A wording rule matches the message outright. Direct rules send an unmistakable ask straight to the one specialist that holds its tools, such as a question about the process engine to the process observer, a note to the case notes specialist, or a case checklist to the checklist specialist, with no hand-over through a domain. The wording rules cover process, case, case workflow, graph, sanctions, administration, models and rules, visualisation, observability and the assistant itself. A rule that cannot name the one leaf that holds the tools names the domain instead, which still costs no routing model call. The research rule follows them. |
| 2     | Continuation | A workflow directed by a graph is half done in this conversation, so the agent carrying it keeps the run.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| 3     | Follow up    | The message reads as a follow up to the previous run and nothing clearly points elsewhere. Described below.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| 4     | Similarity   | The message is close enough in meaning, at a score of 0.80 or above, to the example questions of one specialist, and no other specialist is within 0.03 of it. Two specialists that close are ambiguous and fall through to the model.                                                                                                                                                                                                                                                                                                                                                                                                                               |
| 5     | Model        | A model is asked to choose between the specialists, and is told what the previous run was. A choice that the closeness in meaning flatly contradicts is replaced by the Safeguard stage below.                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| 5b    | Safeguard    | The model chose one specialist but another scores at least 0.70 and at least 0.10 higher than the one it chose against the example questions, so the closer one is used and the stage is recorded as Safeguard.                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| 6     | Default      | Nothing decided, and the generalist keeps the message.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |

Where no wording rule names the one specialist, the domain is chosen from the description and the example questions each
domain carries, which is what the similarity and model stages read. Those of the case domain name what people record
about a case (links to other cases, the analyst's assessment and quality review, regulatory reports and the feedback of
the FIU, suppression requests, legal hold, bulk closing and reassignment, entity risk ratings, sanction exemptions and
replays of the triage prompt), those of case workflow administration add designing and recovering processes, those of
platform operations add the inbound queue and its dead rows, those of access control add the erasure requests for a
subject, and those of model risk add the governance statement of a model.

A question that is arithmetic or exact calculation on values already given, such as the business days between two dates,
whether an IBAN is valid, or how far three stated deposits fall below a stated threshold, belongs to the Exact
Calculation Desk and is routed straight to it, never to the generalist. What the figures are called does not matter:
when every figure needed is in the question, nothing has to be looked up. A question that first needs a record looked up
belongs to the domain that owns the record, even when it ends in arithmetic.

## A follow up stays with the same specialist

When the specialist that answered the previous run is still available to the person asking, and is a domain specialist
rather than the generalist, a message is kept with it if any one of these is so.

| Reading          | What counts                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
|------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Short            | The message is `AskJoobyStickyMaxMessageCharacters` characters or fewer, 60 unless changed. Replies such as "yes", "go ahead" or "and the other one" carry no subject of their own.                                                                                                                                                                                                                                                                                 |
| Pointing back    | The message starts with a word of continuation, such as yes, ok, go ahead, do that, continue, and, also, then, what about, how about or why, or starts with "that" or "this", or says to do, try, apply, use, repeat, fix, explain, show, change, undo or redo "that" or "this", or names "that one" or "this one". Failing those, it is twelve words or fewer and contains one of it, them, those, these, same, above, previous, earlier, again, former or latter. |
| Close in meaning | The message is longer and does not point back, but its closeness in meaning to the example questions of that specialist is at or above `AskJoobyStickyEmbeddingFloor`, 0.6 unless changed. The floor is lower than the 0.80 needed to choose a specialist outright, because a follow up on the same subject rarely repeats its wording.                                                                                                                             |

A clear change of subject always wins over all three. When the message is close in meaning, at 0.80 or above, to the
example questions of a different specialist, and closer than it is to the specialist that answered last, it is routed to
that other specialist by similarity, however short it is. A short message about a new subject is therefore not trapped
with the old one, and a long message that matches neither is routed on its own, through the model.

Three things never produce a follow up. The generalist is never kept, because it is what routing falls back to and
keeping it would only keep a failure. A specialist that has stopped being available to the person asking is not kept.
And `AskJoobyStickyRouting`, True unless changed, turns the whole stage off, so every message is routed on its own.

A domain specialist can always hand a conversation back to the generalist. The follow up stage only chooses where a run
starts.

### What the model is told

When a message reaches the model stage, the instruction to choose a specialist also names the specialist that handled
the previous run and gives the first 300 characters of its reply, with the guidance that if the message follows on from
that reply, such as agreeing, correcting it or asking for more, the same specialist is the right choice unless the
subject has clearly changed. The earlier questions the model was already shown are kept. Nothing is added when there was
no previous run.

### Seeing it

{% comment %}SHOT id=ask-jooby-run-followup
     route=/administration/ask-jooby/conversations
     steps=click:Why the classifier scored a card payment highly, click:Yes do the same for the card model
     frame=page
     state=the page of a one line follow up run, Yes do the same for the card model, routed to the model risk specialist at the follow up stage after an earlier run on the same subject, with the summary line saying how it was routed
     conveys=a short follow up is kept with the specialist that answered the run before, and the page says it was routed as a follow up
     alt=The page of a short follow up run whose summary says it was routed to the model risk specialist as a follow up{% endcomment %}

![The page of a short follow up run whose summary says it was routed to the model risk specialist as a follow up](ask-jooby-run-followup.png)

The summary at the top of a run names the specialist and how it was routed, for example "Routed to model-risk as a
follow up". The runs list shows the same stage beneath the specialist's name. A run routed by this stage is not flagged
as a routing fallback, because no model had to be asked.

## When a route goes wrong

A wrong route spoils the whole conversation, because every later run starts from it. Four safeguards, all in code and
none needing a model, stop a wrong route spreading and make it visible.

| Safeguard                     | What it does                                                                                                                                                                                                                                                                                 |
|-------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A guess does not stick        | A follow up is kept with the previous specialist only when that route was decided by a rule, by meaning, by continuity, by the conversation or by a pin. A route a model guessed (Model, Safeguard, Default) is never kept, so the next message is routed afresh.                            |
| A clearly closer subject wins | A follow up is also dropped when another specialist scores at least 0.70 and at least 0.10 more than the previous one, even though it is below the 0.80 needed to choose it outright.                                                                                                        |
| A decline is not repeated     | When the previous reply says the request is outside the specialist's scope, or that it has no tool for it, or points to another specialist, the next message is not kept with it, the workflow continuity stage does not return to it and it is left out of the candidates for that message. |
| A guess is cross checked      | A model's choice is compared with the closeness in meaning and replaced when the evidence is clearly against it, as in the Safeguard stage above.                                                                                                                                            |

The route and how it was decided are shown on the chat (the hand-over line carries the stage and the confidence) and on
the [Ask Jooby conversations page](../Administering/ConversationSearch.html), and the run health names a route that a
model guessed ("Route uncertain", which does not downgrade the run) and a reply that declined ("Route declined", which
makes the run Watching). See [Run health](RunHealth.html).

A run is not run a second time on another specialist after it declines in the middle of a reply: the decline is detected
after the reply, and protects the next message.

## A long conversation is summarised without losing the thread

Past a point a conversation is too long to send in full with every message, so in the background, once a run has
finished, the older part is folded into a summary. That happens when 60 messages, or 80,000 characters, have built up
since the last summary. The summary stands in for what it covers, and the messages after it follow in full.

The most recent messages are not folded in, and the summary is written under fixed headings.

### The last messages stay as they were written

`AskJoobyCompactionKeepVerbatimMessages`, 6 unless changed, is how many of the most recent messages stay in the
conversation exactly as written, after the summary. With the default, the last three exchanges are in front of the model
as they happened, so the reply to "yes, do that" is not understood from a paraphrase of the thing it referred to.

A summary is made only when there is something older than those messages to fold in. A later summary carries the earlier
summary with it, so nothing is lost between rounds, and the messages that were kept are folded in the next time, once
newer ones have taken their place.

### The summary has six headings

With `AskJoobyStructuredSummary` True, the default, the model is asked to write the summary under these headings, in
this order.

| Heading                           | What goes under it                                                                                                                                     |
|-----------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------|
| Current goal                      | What the person is trying to achieve now, in a sentence or two.                                                                                        |
| Constraints and user instructions | Every constraint, preference or instruction stated and still in force, such as a date range, a model, a tenant or a format, in the person's own terms. |
| Established facts                 | What has been found or decided, each with the identifiers, such as ids, names and keys, and the data pointer it rests on, copied exactly.              |
| Tried and failed                  | What was attempted and did not work, and why, so it is not repeated.                                                                                   |
| Open threads and next step        | What is unanswered or half done, and the single next step.                                                                                             |
| Last user ask (verbatim)          | The person's last request, word for word.                                                                                                              |

The last heading is not left to the model. The text under it is copied by the platform from the conversation, cut at
2,000 characters, so it is exact however the model chose to paraphrase it. If the model leaves out one of the other
headings it is added with "None recorded.", and if it writes the summary as ordinary prose, with no headings at all, the
prose is kept under Established facts and the other headings are added empty, so a summary always has the same shape.
With the setting False the model writes a single plain paragraph and it is stored as written.

### A summary that fails is seen, not skipped

The model has `AskJoobyCompactionTimeoutSeconds`, 60 unless changed, to write the summary. If it takes longer, fails,
returns nothing, or the summary cannot be saved, the conversation is left exactly as it was, so no message is lost, the
failure is written to the application log and a **Summary failed** event is recorded against the run that triggered it.
The next run tries again.

The events are shown in the Events tab of the run on the Ask Jooby conversations page.

| Event            | Shown as                | Detail                                                                                                                                                                           |
|------------------|-------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Compacted        | Conversation summarised | How many messages were folded in, how many were kept word for word and the size before and after.                                                                                |
| CompactionFailed | Summary failed          | The reason, Timeout, Error or EmptySummary, how many messages would have been folded in and the time allowed. The text of an error is never shown; it is in the application log. |

{% comment %}SHOT id=ask-jooby-run-compaction
     route=/administration/ask-jooby/conversations
     steps=click:Why the classifier scored a card payment highly, click:Yes do the same for the card model, open-tab:Events
     frame=page
     state=the Events tab of the follow up run showing one Conversation summarised event with how many messages were summarised and how many were kept word for word
     conveys=a summary made after a run is recorded against that run with the number of messages kept word for word
     alt=The Events tab of a run showing a Conversation summarised event with 64 messages summarised and the last 6 kept word for word{% endcomment %}

![The Events tab of a run showing a Conversation summarised event with 64 messages summarised and the last 6 kept word for word](ask-jooby-run-compaction.png)

{% comment %}SHOT id=ask-jooby-run-compaction-failed
     route=/administration/ask-jooby/conversations
     steps=click:Why the classifier scored a card payment highly, click:Why did the fraud classifier score the large card payment so highly?, open-tab:Events
     frame=page
     state=the Events tab of an earlier run showing a Summary failed event whose reason is that the summary took longer than the 60 seconds allowed
     conveys=a summary that timed out leaves the conversation as it was and shows as an event instead of being skipped silently
     alt=The Events tab of a run showing a Summary failed event saying the summary took longer than the 60 seconds allowed{% endcomment %}

![The Events tab of a run showing a Summary failed event saying the summary took longer than the 60 seconds allowed](ask-jooby-run-compaction-failed.png)

A conversation that is never summarised for want of an embedding provider or a database connection string is not an
event, because nothing was attempted. The application log says why.

## Settings

All six are in the Routing and context group of the [settings page](../Administering/Settings.html#routing-and-context),
where each can be seen with the value in force and its source, changed, versioned and reverted without a restart.

{% comment %}SHOT id=ask-jooby-settings-routing
     route=/administration/ask-jooby-settings
     steps=fill:Find a setting=Routing and context
     frame=page
     state=the settings list filtered to the Routing and context group, the six settings listed with the value in force, its source and the default
     conveys=the routing and summary settings are listed with their value, source and default and are opened with Edit to change them
     alt=The Ask Jooby settings list filtered to the Routing and context group, each setting with its value in force, its source and its default{% endcomment %}

![The Ask Jooby settings list filtered to the Routing and context group, each setting with its value in force, its source and its default](ask-jooby-settings-routing.png)

| Setting                                  | Default | What it does                                                                                                      |
|------------------------------------------|---------|-------------------------------------------------------------------------------------------------------------------|
| `AskJoobyStickyRouting`                  | True    | Whether a follow up is kept with the specialist that answered the run before. A tenant may change it.             |
| `AskJoobyStickyMaxMessageCharacters`     | 60      | The longest message that counts as a short follow up. A tenant may change it between 10 and 400.                  |
| `AskJoobyStickyEmbeddingFloor`           | 0.6     | The similarity that keeps a longer message with the last specialist. Landlord only.                               |
| `AskJoobyCompactionKeepVerbatimMessages` | 6       | How many of the most recent messages stay word for word after a summary. A tenant may change it between 2 and 40. |
| `AskJoobyStructuredSummary`              | True    | Whether summaries are written under the six headings. A tenant may change it.                                     |
| `AskJoobyCompactionTimeoutSeconds`       | 60      | The time the model has to write a summary. A tenant may change it between 1 and 600 seconds.                      |
