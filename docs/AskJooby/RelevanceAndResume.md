---
layout: default
title: Relevance and Continue
nav_order: 19
parent: Ask Jooby
---

# Relevance and Continue: answers that address the question, and turns that can be picked up

Three things go wrong with an Ask Jooby answer that the limits and the drift detector do not catch. A documentation search can return passages that have nothing to do with the question, and the model then builds on them. A well supported answer can still answer a different question from the one asked. And a turn that is stopped by a limit leaves the person to start again and explain again. This page covers what was added for each, and the one-click flag that lets a person say "that was not what I asked", which is the most direct label of a turn that went wrong.

## What a documentation search returns

A search of the documentation, the Pasture, returns passages called Bites. Each Bite used to arrive inside a block headed in capitals as critical context, whether or not it was relevant, so a model that asked a question the documentation does not cover was handed the three nearest Bites and told they were critical. The wrapper is gone. A search now returns a plain heading that says the Bites are listed most relevant first, and under the heading of each Bite that the reranker scored, a line giving its relevance score. A low score is a signal the model can read: this Bite may not answer the question.

The number of Bites a search returns by default is now three everywhere. The catalogue said three and the code behind it said five wherever the setting was not read, so a test, a validation pass or an unconfigured caller could get five. Both now come from one constant, and a test fails if the two drift apart again.

### The relevance floor

Showing the score does not stop a search returning noise, so there is a floor. `AskJoobyRelevanceFloor` is a score. A Bite the reranker scores below it is left out, and when every Bite falls below it the search says so instead of returning them:

> No sufficiently relevant Bites. The reranker's best relevance score was -3.1, below the floor of 0, so nothing was returned rather than Bites that probably do not answer this. The Pasture may not cover this question.

The model is told to ask a materially different question or to say plainly that the Pasture did not confirm the point, which is the behaviour wanted. When some Bites clear the floor and others do not, the ones below it are left out and the heading says how many.

**The floor is off until it has been calibrated.** The setting has no default, and while it is unset a search returns its best Bites whatever they score. This is deliberate. The reranker has a scale of its own, it can answer with a raw score rather than a probability, and a genuinely relevant Bite can score deeply negative on some queries. A floor chosen by guesswork would silently drop good Bites, and a model that is told nothing relevant exists will say so. The floor also has no effect while reranking is switched off, because the fused search score that is used then is on a different scale.

`AskJoobyRerankerMinScore` is an older, blunter control that does the same cut earlier, before the number of Bites is chosen, and which makes a search come back with the plain "No matching Bites found" and no explanation. It is left at its permissive value. Use the floor, not that setting.

#### Calibrating the floor

Calibration needs real questions, and it is done once per reranker model and again if the model is changed. Nothing here can be done in a test, because it needs the live reranker and the real documentation.

1. Choose about thirty questions that people actually ask, spread across the areas of the product, including some the documentation does not cover. A question that is answered and a question that is not are both needed.
2. Ask each in a fresh conversation with the floor unset, in the environment that will use it.
3. For each question, note which of the Bites returned actually answered it, and read the relevance score under each Bite. The scores are stored with the tool result, so this query lists every score a search has returned for the period, newest first, ready to be matched against the notes.

```sql
SELECT r."Id" AS run,
       left(r."Task", 80) AS asked,
       (regexp_matches(c."Result", 'Relevance score: (-?[0-9.]+)', 'g'))[1]::numeric AS score
FROM "AskJoobyToolCall" c
JOIN "AskJoobyRun" r ON r."Id" = c."AskJoobyRunId"
WHERE c."ToolName" = 'SearchRag'
  AND c."CreatedDate" > now() - interval '1 day'
ORDER BY c."Id" DESC;
```

4. Find the highest score among Bites that did not help, and the lowest among Bites that did. If the first is below the second, any value between them is a floor that keeps what helps and drops what does not, and a value nearer the lower end is the safer choice because losing a useful Bite costs more than keeping a useless one. If the two ranges overlap, the scores do not separate good from bad for this model and a floor would do harm, so leave it unset.
5. Set the floor on the [settings page](Settings.html#retrieval) and repeat the thirty questions. Check that none of the questions that were answered now says nothing relevant was found. Every change to the setting is versioned, so it can be reverted from the history.

## Checking that the answer addresses the request

When validation is on, a second pass already checks each answer against the documentation and the tool results behind it, to catch invented names and values. That check asks whether what was said is supported. It never asked whether the answer was the one wanted, so an answer that was perfectly grounded and beside the point passed.

The same pass now also gives a verdict on that. It returns, in the same call and so at no extra cost, one of three words: yes, when the answer addresses what was asked, partly, when it addresses only part, and no, when it addresses a different question or none. When the turn had written a plan, the pass is also given the steps and returns the numbers of the steps the answer does not address.

A verdict of yes changes nothing. A verdict of partly or no does three things:

- A note is added to the end of the answer, in the same way as the note for a claim the documentation could not confirm. It says the answer addresses only part of the question, or does not address it, lists the plan steps that were left unaddressed when there was a plan, and says that this is a judgement about relevance and not a finding that anything stated is wrong.
- An Off ask badge is raised on the turn on the [runs monitor](RunMonitor.html), which can be used as a filter.
- An Answer checked against the request event is recorded on the turn with the verdict, the step numbers and whether there was a plan.

The event is recorded for every verdict, including yes, so that the proportion of answers judged to address the request can be counted over time and compared before and after a change to a setting. It is a judgement made by a model, so it will sometimes be wrong; a note that says the answer does not address the question is advice to the reader and not a block on the answer.

`AskJoobyOnTaskCheck` switches the verdict off. With it off the instruction is not sent, nothing is recorded and no note is added.

### How far a revision can go

When the check finds something unsupported, the answer is sent back to the agent to be revised and checked again. That revision is a small piece of work after the answer has already been shown, and until now it had no limits except the general cap on model calls. It is now bounded the way a turn is:

- It cannot send out specialists. Its tools are the ones that look things up and nothing that delegates, and it writes no plan.
- `AskJoobyReviseMaxIterations`, 8, limits its model calls. After that the tools are taken away and it is asked to give its answer.
- `AskJoobyValidationWallClockSeconds`, 90, limits how long the validation pass may take before it is given up on and the draft is used as it stands. The same limit bounds each revision, which is given a short further allowance to finish its answer once the limit is reached. The ninety seconds used to be fixed in the code.
- `AskJoobyMaxRevisionsPerTurn`, 1, limits how many times an answer may be sent back. After the last allowed revision a note is added to the answer instead of trying again.

## Continue

A turn that is stopped, by a limit or by someone pressing Stop, answers from the evidence it had and says why it stopped. The message used to say to ask Jooby to carry on, but the next turn knew nothing about the plan or what had been found, so carrying on meant starting again.

When a turn ends for any reason other than completing, two things are now stored with it: the plan as it stood, with the status of every step, and a short digest of the evidence it had gathered. The digest is built by code from the record of the turn, not written by the model. It lists the tool calls that were made, with the head of what each returned or why it failed so that the next turn does not repeat a call that already failed, and the first lines of what each specialist reported, in no more than `AskJoobyResumeDigestCharacters` characters. A turn that ended early with no plan and nothing gathered has nothing to continue and offers nothing.

### Continuing

When a reply ends early, the chat shows a Continue button under it. Pressing it sends the message Continue and starts the next turn with the earlier one named. That turn is different from a fresh one in three ways:

- Its first model call is given a note, added by the platform for that call only and never stored in the conversation, that says the turn continues one that stopped and why, gives the original request word for word, shows the plan with its marks as it stood, and gives the evidence digest. It says to carry on from the first step that is not done and not to repeat work the evidence covers.
- The plan is restored, so the later reminders of the request and the current step reflect where the earlier turn got to, and they quote the original request and not the word Continue. Specialists sent out are also given the original request.
- A Continued an earlier turn event is recorded on the new turn naming the turn it picked up, why that one stopped, how many plan steps were carried over, and whether the person pressed the button or typed.

Typing continue, carry on, go on, keep going, resume or pick up where you left off does the same without the button. The phrase has to be on its own, optionally with please or thanks, so a real question that happens to contain the word continue is not mistaken for it. A typed phrase continues the latest turn in the conversation, if that turn stopped early.

A turn is continued once. A second press, from a second browser tab for example, starts a normal turn. A turn can only be continued in the conversation it belongs to and by someone in the same tenant, and an identifier from anywhere else is ignored and the message is treated as an ordinary one. A turn that was cancelled by closing the browser stores nothing to continue, because it never reached the end where the plan and digest are saved, and a turn that completed has nothing to continue.

`AskJoobyResumeEnabled` switches it off, and with it off every message starts cold and no button is offered.

## Not what I asked

Every answer in the chat has a button, Not what I asked, beside the thumbs. Pressing it marks that answer. It records a Flagged: not what was asked event on the turn that produced it, raises a Not what I asked badge on the turn, and the button is disabled and a short confirmation is shown. Pressing it again on the same answer records nothing more.

It is a flag on a turn, not a rating of an answer. The thumbs are for teaching the Salt Lick what a good or bad answer looks like. This button says that the turn did not do what was asked, which is the label that is hardest to get any other way. A person flags the turns that wandered far more reliably than any detector could find them, and a collection of flagged turns is what the thresholds of the [drift detector](StayingOnTrail.html) should be checked against before it is moved from observing to steering. Only the person who owns the conversation can flag its answers.

## Seeing it

{% comment %}SHOT id=ask-jooby-run-offask
     route=/administration/ask-jooby/runs
     steps=click:Which tenants had the highest model risk this quarter and what drove it, open-tab:Events
     frame=page
     state=the page of a turn whose answer was judged to address only part of the question and was then flagged by the person who asked, with its Events tab open listing the plan written, the verdict that the answer addressed only part of the request naming the unaddressed step, and the flag
     conveys=a turn that did not address the request carries the Off ask and Not what I asked badges, and its events show the verdict, the step it left out and the flag
     alt=The Events tab of a turn showing a Plan written event, an Answer checked against the request event saying the answer addressed only part of the request and that plan step 3 was not addressed, and a Flagged event{% endcomment %}

![The Events tab of a turn showing a Plan written event, an Answer checked against the request event saying the answer addressed only part of the request and that plan step 3 was not addressed, and a Flagged event](ask-jooby-run-offask.png)

On the runs monitor a turn judged to address only part of the request, or none of it, carries the Off ask badge, and a turn the person flagged carries Not what I asked. Both can be used as filters. The Events tab lists the verdict with the step numbers it names, and the flag with the message it was made on.

{% comment %}SHOT id=ask-jooby-chat-flag
     route=/ask-jooby
     steps=click:Highest model risk this quarter
     frame=viewport
     state=the Ask Jooby page with a conversation open whose answer carries the note that it addressed only part of the question, with the thumbs and the Not what I asked button under the answer
     conveys=the answer shows the note about what it left out and offers the Not what I asked button beside the thumbs
     alt=An Ask Jooby conversation showing an answer that ends with a note saying it addresses only part of what was asked and names the plan step it left out, with thumbs buttons and a Not what I asked button beneath it{% endcomment %}

![An Ask Jooby conversation showing an answer that ends with a note saying it addresses only part of what was asked and names the plan step it left out, with thumbs buttons and a Not what I asked button beneath it](ask-jooby-chat-flag.png)

{% comment %}SHOT id=ask-jooby-run-resume
     route=/administration/ask-jooby/runs
     steps=click:Continue, open-tab:Events
     frame=page
     state=the page of a turn that was started by pressing Continue, with its Events tab open showing the Continued an earlier turn event naming the turn it picked up, the reason that turn stopped and the number of plan steps carried over
     conveys=a continued turn records which turn it picked up, why that one stopped and how much of its plan came with it
     alt=The Events tab of a turn showing a Continued an earlier turn event that names the turn it picked up, says it had stopped because of the time limit and that three plan steps were carried over{% endcomment %}

![The Events tab of a turn showing a Continued an earlier turn event that names the turn it picked up, says it had stopped because of the time limit and that three plan steps were carried over](ask-jooby-run-resume.png)

A turn that was started by Continue appears on the runs monitor as a normal turn, and its Events tab shows the Continued an earlier turn event. The turn it continued stays in the list with its own stop reason, which is how a long piece of work shows as a chain of turns.

## Settings

All of them are on the [settings page](Settings.html), where each is shown with the value in force and its source, and can be changed, versioned and reverted without a restart. Each applies from the next turn.

{% comment %}SHOT id=ask-jooby-settings-validation
     route=/administration/ask-jooby-settings
     steps=fill:Find a setting=revision
     frame=section:Validation and suggestions
     state=the Validation and suggestions group of settings filtered to the settings that mention a revision, showing the check against the evidence and the three limits on the validation pass and on revisions, each with its description, the default and the allowed range
     conveys=the limits on the validation pass and on a revision are edited in place with their ranges beside them
     alt=The Validation and suggestions group of settings filtered to those that mention a revision, with the limits on the validation pass, the model calls a revision may make and the revisions allowed for one answer, each with a description, the default and the allowed range{% endcomment %}

![The Validation and suggestions group of settings filtered to those that mention a revision, with the limits on the validation pass, the model calls a revision may make and the revisions allowed for one answer, each with a description, the default and the allowed range](ask-jooby-settings-validation.png)

| Setting | Default | What it does |
|---|---|---|
| `AskJoobyRelevanceFloor` | unset | Smallest reranker score a returned Bite may have. Unset means off. Landlord only. Calibrate before setting. |
| `AskJoobyOnTaskCheck` | True | The validation pass also judges whether the answer addresses the request. A tenant may change it. |
| `AskJoobyValidationWallClockSeconds` | 90 | Time allowed for the validation pass, and for each revision. A tenant may lower it, from 1 to 600. |
| `AskJoobyReviseMaxIterations` | 8 | Model calls a revision may make. A tenant may lower it, from 1 to 40. |
| `AskJoobyMaxRevisionsPerTurn` | 1 | Times an answer may be sent back for revision. A tenant may lower it, from 1 to 3. |
| `AskJoobyResumeEnabled` | True | Whether a turn that ended early keeps its plan and digest and can be continued. A tenant may change it. |
| `AskJoobyResumeDigestCharacters` | 2400 | Longest evidence digest kept for continuing, from 200 to 8000. A tenant may change it. |

## Measuring whether it helps

Two of these changes are judgements by a model and one is a label from a person, and none of them is useful until they can be counted over time. Everything below is a count over the events and badges the turns already record.

```sql
SELECT date_trunc('day', e."CreatedDate") AS day,
       count(*) FILTER (WHERE e."DetailJson" LIKE '%"addresses":"Yes"%') AS yes,
       count(*) FILTER (WHERE e."DetailJson" LIKE '%"addresses":"Partial"%') AS partly,
       count(*) FILTER (WHERE e."DetailJson" LIKE '%"addresses":"No"%') AS no
FROM "AskJoobyTurnEvent" e
WHERE e."KindId" = 16
GROUP BY 1 ORDER BY 1 DESC;
```

The same query with 13 for the kind counts flags, and with 12 counts turns started by Continue. The share of answers judged to address the request, the number of flags per hundred turns and the number of continued turns that then completed are the three figures to watch before and after a change to a setting, and the settings stamp of each turn says which settings applied.

## Limits of what was built

The verdict is only as good as the model that gives it, and it was added without a labelled set of turns to measure it against, so it ships on with a note that is deliberately mild. The relevance floor ships off for the reason given above. A turn that was cancelled by closing the browser cannot be continued. The digest is a list of what was found, not a record of reasoning, so a continued turn re-derives anything that depended on thinking that was never written down.
